using System;
using System.Diagnostics;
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
        Select(group.Selected);
        if(selectOnly)return true;
        if(!PhotoShell.IsDefault())return false;
        var request=new ExplorerAlbum(group.Selected);
        request.age.Start();
        var worker=new Thread(request.Run){IsBackground=true};
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
        // If Explorer is busy, leave the selection to the user. Never retry an activation.
        worker.Join(4800);
        return request.gate.Finish();
    }
    static bool FolderWindow(IntPtr handle){
        if(handle==IntPtr.Zero)return false;
        var cls=new StringBuilder(128);
        if(GetClassName(handle,cls,cls.Capacity)==0||cls.ToString()!="CabinetWClass")return false;
        uint pid;GetWindowThreadProcessId(handle,out pid);
        using(var process=Process.GetProcessById((int)pid))
            return String.Equals(process.ProcessName,"explorer",StringComparison.OrdinalIgnoreCase);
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
            if(!PhotoShell.IsDefault()||!File.Exists(path)||!((SelectionItemPattern)sel).Current.IsSelected||
               !FolderWindow(hwnd)||hwnd!=GetForegroundWindow()||age.ElapsedMilliseconds>=4200)return;
            if(!gate.Claim())return;
            try{((InvokePattern)inv).Invoke();}
            catch(Exception){gate.Failed();}
            return;
        }
    }
}
}
