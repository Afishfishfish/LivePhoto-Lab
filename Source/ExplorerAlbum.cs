using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace LivePhotoLab {
// Open one selected preview from the real folder view. Photos owns all subsequent navigation.
internal sealed class ExplorerAlbum {
    [DllImport("shell32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int SHParseDisplayName(string path,IntPtr context,out IntPtr pidl,uint flags,IntPtr attrs);
    [DllImport("shell32.dll",ExactSpelling=true)]
    static extern int SHOpenFolderAndSelectItems(IntPtr absolute,uint count,IntPtr children,uint flags);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder text,int capacity);

    delegate bool TopWindow(IntPtr window,IntPtr unused);
    [DllImport("user32.dll")]static extern bool EnumWindows(TopWindow visit,IntPtr unused);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr window,StringBuilder text,int size);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr window,int command);

    readonly HashSet<IntPtr> before=new HashSet<IntPtr>();
    bool captured;
    IntPtr folder;
    uint folderPid;
    readonly string path;
    readonly Stopwatch age=new Stopwatch();
    internal sealed class Once {
        int state;  // 0 waiting, 1 activation claimed, 2 manual
        internal bool Waiting {get{return Volatile.Read(ref state)==0;}}
        internal bool Claim(){return Interlocked.CompareExchange(ref state,1,0)==0;}
        internal bool Finish(){return Interlocked.CompareExchange(ref state,2,0)==1;}
        internal void Failed(){Interlocked.Exchange(ref state,2);}
    }
    readonly Once gate=new Once();
    ExplorerAlbum(string selected){path=selected;}

    static void Select(string file){
        IntPtr pidl=IntPtr.Zero;
        try{
            if(SHParseDisplayName(file,IntPtr.Zero,out pidl,0,IntPtr.Zero)==0&&pidl!=IntPtr.Zero&&
               SHOpenFolderAndSelectItems(pidl,0,IntPtr.Zero,0)==0)return;
        }finally{if(pidl!=IntPtr.Zero)Marshal.FreeCoTaskMem(pidl);}
        PhotoShell.Open(file,"manual");
    }
    internal static bool Open(Album group,bool selectOnly){
        if(group==null||group.Selected==null||!group.Paths.Contains(group.Selected))
            throw new IOException("没有可选的组内预览。");
        foreach(string file in group.Paths)if(!File.Exists(file))throw new IOException("内存相册已失效。");
        var request=new ExplorerAlbum(group.Selected);
        if(!selectOnly)request.captured=EnumWindows(delegate(IntPtr w,IntPtr unused){
            request.before.Add(w);return true;
        },IntPtr.Zero);
        Select(group.Selected);
        if(selectOnly)return true;
        if(!PhotoShell.IsDefault(Path.GetExtension(group.Selected)))return false;
        request.age.Start();
        var worker=new Thread(request.Run){IsBackground=true};
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
        // If Explorer is busy, leave the selection to the user. Never retry an activation.
        worker.Join(4800);
        bool launched=request.gate.Finish();
        if(launched&&request.folder!=IntPtr.Zero)group.Presenter=request;
        return launched;
    }
    static bool FolderWindow(IntPtr handle){
        if(handle==IntPtr.Zero)return false;
        var cls=new StringBuilder(128);
        if(GetClassName(handle,cls,cls.Capacity)==0||cls.ToString()!="CabinetWClass")return false;
        uint pid;GetWindowThreadProcessId(handle,out pid);
        using(var process=Process.GetProcessById((int)pid))
            return String.Equals(process.ProcessName,"explorer",StringComparison.OrdinalIgnoreCase);
    }
    // Never close an Explorer window. Minimize only a new, dedicated view and
    // only after the matching Photos window has taken the foreground.
    internal void OnPhotoVisible(IntPtr photos){
        if(folder==IntPtr.Zero||photos==IntPtr.Zero)return;
        var thread=new Thread(new ThreadStart(delegate{
            try{
                // Photos may set its title before it takes focus. Only wait while
                // the original temporary folder is still in the foreground.
                for(int i=0;i<25&&GetForegroundWindow()==folder;i++)Thread.Sleep(100);
                if(!Dedicated(photos))return;
                var root=AutomationElement.FromHandle(folder);
                var tabs=root.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem));
                if(tabs.Count!=1)return;
                var name=new OrCondition(
                    new PropertyCondition(AutomationElement.NameProperty,Path.GetFileName(path)),
                    new PropertyCondition(AutomationElement.NameProperty,Path.GetFileNameWithoutExtension(path)));
                var match=new AndCondition(name,
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));
                if(root.FindFirst(TreeScope.Descendants,match)==null||!Dedicated(photos))return;
                ShowWindowAsync(folder,7); // SW_SHOWMINNOACTIVE
            }catch(Exception){/* Switching away or inaccessible UI leaves the folder as-is. */}
        })){IsBackground=true};
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }
    bool Dedicated(IntPtr photos){
        if(!captured||before.Contains(folder)||IsIconic(folder)||!FolderWindow(folder))return false;
        uint pid;GetWindowThreadProcessId(folder,out pid);
        if(folderPid==0||pid!=folderPid)return false;
        string leaf=Path.GetFileName(Path.GetDirectoryName(path));
        var title=new StringBuilder(1024);
        if(!leaf.StartsWith("View-",StringComparison.Ordinal)||leaf.Length!=37||
            GetWindowText(folder,title,title.Capacity)<=0||
            title.ToString().IndexOf(leaf,StringComparison.OrdinalIgnoreCase)<0)return false;
        return age.ElapsedMilliseconds<12000&&GetForegroundWindow()==photos;
    }
    void Run(){
        try{TryView();}catch(Exception){/* Keep Explorer open for an explicit double-click. */}
    }
    void TryView(){
        string full=Path.GetFileName(path),hidden=Path.GetFileNameWithoutExtension(path);
        var names=new OrCondition(new PropertyCondition(AutomationElement.NameProperty,full),
                                  new PropertyCondition(AutomationElement.NameProperty,hidden));
        var match=new AndCondition(names,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));
        while(age.ElapsedMilliseconds<4200&&gate.Waiting){
            Thread.Sleep(105);
            IntPtr hwnd=GetForegroundWindow();
            if(!FolderWindow(hwnd))continue;
            var root=AutomationElement.FromHandle(hwnd);
            var item=root.FindFirst(TreeScope.Descendants,match);
            if(item==null||item.Current.IsOffscreen)continue;
            object sel,inv,container;
            if(!item.TryGetCurrentPattern(SelectionItemPattern.Pattern,out sel))continue;
            var selection=((SelectionItemPattern)sel).Current;
            if(!selection.IsSelected||selection.SelectionContainer==null)continue;
            if(!selection.SelectionContainer.TryGetCurrentPattern(SelectionPattern.Pattern,out container))return;
            var chosen=((SelectionPattern)container).Current.GetSelection();
            if(chosen.Length!=1||!Automation.Compare(chosen[0],item))return;
            if(!item.TryGetCurrentPattern(InvokePattern.Pattern,out inv))return;
            if(!PhotoShell.IsDefault(Path.GetExtension(path))||!File.Exists(path)||!((SelectionItemPattern)sel).Current.IsSelected||
               !FolderWindow(hwnd)||hwnd!=GetForegroundWindow()||age.ElapsedMilliseconds>=4200)return;
            if(!gate.Claim())return;
            if(captured&&!before.Contains(hwnd)){
                GetWindowThreadProcessId(hwnd,out folderPid);
                folder=hwnd;
            }
            try{((InvokePattern)inv).Invoke();}
            catch(Exception){gate.Failed();}
            return;
        }
    }
}
}
