using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LivePhotoLab {
// A private Shell folder view on the caller's STA. The parent Form is never shown.
// The view stays alive until Photos closes, so the Shell can still query the folder.
internal sealed class QuietAlbum : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct Settings { public uint Mode,Flags; }

    // Unused COM slots are deliberately not called. Follow the native interface
    // order, including the inherited IFolderView methods before IFolderView2.
    [ComImport,Guid("DFD3B6B5-C10C-4BE9-85F6-A66969F402F6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBrowser {
        [PreserveSig]int Initialize(IntPtr hwnd,ref Rect bounds,ref Settings settings);
        [PreserveSig]int Destroy();
        void SetRect(); void SetPropertyBag(); void SetEmptyText(); void SetFolderSettings();
        void Advise(); void Unadvise();
        [PreserveSig]int SetOptions(uint options);
        void GetOptions();
        [PreserveSig]int BrowseToIDList(IntPtr folder,uint flags);
        void BrowseToObject(); void FillFromObject(); void RemoveAll();
        [PreserveSig]int GetCurrentView(ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IView view);
    }
    [ComImport,Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IView {
        void GetCurrentViewMode(); void SetCurrentViewMode(); void GetFolder(); void Item();
        [PreserveSig]int ItemCount(uint flags,out int count);
        void Items(); void GetSelectionMarkedItem(); void GetFocusedItem(); void GetItemPosition();
        void GetSpacing(); void GetDefaultSpacing(); void GetAutoArrange();
        [PreserveSig]int SelectItem(int index,uint flags);
        void SelectAndPositionItems();
        void SetGroupBy(); void GetGroupBy(); void SetViewProperty(); void GetViewProperty();
        void SetTileViewProperties(); void SetExtendedTileViewProperties(); void SetText();
        void SetCurrentFolderFlags(); void GetCurrentFolderFlags(); void GetSortColumnCount();
        void SetSortColumns(); void GetSortColumns();
        [PreserveSig]int GetItem(int index,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IItem item);
        void GetVisibleItem(); void GetSelectedItem();
        [PreserveSig]int GetSelection([MarshalAs(UnmanagedType.Bool)]bool noneImpliesFolder,
            [MarshalAs(UnmanagedType.Interface)]out ISelection selection);
        void GetSelectionState();
        [PreserveSig]int InvokeVerbOnSelection([MarshalAs(UnmanagedType.LPStr)]string verb);
    }
    [ComImport,Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISelection {
        void BindToHandler(); void GetPropertyStore(); void GetPropertyDescriptionList(); void GetAttributes();
        [PreserveSig]int GetCount(out uint count);
        [PreserveSig]int GetItemAt(uint index,[MarshalAs(UnmanagedType.Interface)]out IItem item);
    }
    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItem {
        void BindToHandler(); void GetParent();
        [PreserveSig]int GetDisplayName(uint kind,[MarshalAs(UnmanagedType.LPWStr)]out string name);
    }
    [DllImport("shell32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int SHParseDisplayName(string path,IntPtr context,out IntPtr pidl,uint flags,IntPtr attrs);

    IBrowser browser;
    Form owner;
    bool initialized,attempted;
    static void Release(object value){
        if(value!=null)Marshal.ReleaseComObject(value);
    }
    static void Check(int hr){
        if(hr<0)Marshal.ThrowExceptionForHR(hr);
    }
    void CreateView(string directory){
        if(Application.OleRequired()!=System.Threading.ApartmentState.STA)
            throw new InvalidOperationException("需要 STA 线程。");
        owner=new Form{ShowInTaskbar=false,Width=800,Height=540};
        var cls=new Guid("71F96385-DDD6-48D3-A0C1-AE06E8B055FB");
        browser=(IBrowser)Activator.CreateInstance(Type.GetTypeFromCLSID(cls,true));
        var rect=new Rect{Right=760,Bottom=480};
        var settings=new Settings{Mode=4,Flags=0x40}; // details, single selection
        Check(browser.Initialize(owner.Handle,ref rect,ref settings));
        initialized=true;
        Check(browser.SetOptions(0x89)); // navigate once, no travel log or persisted view state
        IntPtr folder=IntPtr.Zero;
        try{
            Check(SHParseDisplayName(directory,IntPtr.Zero,out folder,0,IntPtr.Zero));
            if(folder==IntPtr.Zero)throw new DirectoryNotFoundException();
            Check(browser.BrowseToIDList(folder,0));
        }finally{if(folder!=IntPtr.Zero)Marshal.FreeCoTaskMem(folder);}
    }
    static string FilePath(IItem item){
        string path;
        return item!=null&&item.GetDisplayName(0x80058000,out path)==0?path:null; // SIGDN_FILESYSPATH
    }
    // Require exactly the page we published. The Shell may enumerate it in a different order.
    internal static int FindStart(List<string> expected,string selected,string[] actual){
        if(actual.Length!=expected.Count||actual.Length==0)return -1;
        var pending=new HashSet<string>(expected,StringComparer.OrdinalIgnoreCase);
        int result=-1;
        for(int i=0;i<actual.Length;i++){
            if(String.IsNullOrEmpty(actual[i])||!pending.Remove(actual[i]))return -1;
            if(String.Equals(actual[i],selected,StringComparison.OrdinalIgnoreCase))result=i;
        }
        return result;
    }
    static bool Select(IView view,Album album,ref string step){
        int count;
        step="枚举相册";
        if(view.ItemCount(2,out count)!=0)return false; // SVGIO_ALLVIEW
        step="相册 "+count+" / "+album.Paths.Count;
        if(count!=album.Paths.Count)return false;
        var actual=new string[count];
        Guid id=typeof(IItem).GUID;
        for(int i=0;i<count;i++){
            step="读取第 "+(i+1)+" 张";
            IItem item=null;
            try{
                if(view.GetItem(i,ref id,out item)!=0)return false;
                actual[i]=FilePath(item);
            }finally{Release(item);}
        }
        step="核对路径";
        int index=FindStart(album.Paths,album.Selected,actual);
        if(index<0)return false;
        step="选择起始图";
        if(view.SelectItem(index,0x15)!=0)return false; // select, deselect others, focus
        step="核对选中项";
        ISelection selection=null;
        IItem chosen=null;
        try{
            uint total;
            return view.GetSelection(false,out selection)==0&&selection!=null&&
                selection.GetCount(out total)==0&&total==1&&selection.GetItemAt(0,out chosen)==0&&
                String.Equals(FilePath(chosen),album.Selected,StringComparison.OrdinalIgnoreCase);
        }finally{Release(chosen);Release(selection);}
    }
    static void VerifyHandler(string file){
        if(!Album.IsStill(file)||!File.Exists(file)||!PhotoShell.IsDefault(Path.GetExtension(file)))
            throw new IOException("未确认起始预览可由微软「照片」默认打开。请使用兼容试用。");
    }
    internal void Open(Album album){
        if(browser!=null||attempted)throw new InvalidOperationException();
        string path=album.Selected;
        VerifyHandler(path);
        string step="创建视图";
        try{
            CreateView(Path.GetDirectoryName(path));
            step="读取相册";
            var elapsed=Stopwatch.StartNew();
            Guid id=typeof(IView).GUID;
            int timeout=album.Paths.Count>12?30000:5000;
            while(elapsed.ElapsedMilliseconds<timeout){
                // Only the private control exists at this point; pump Shell enumeration
                // before the tray's regular message loop starts.
                Application.DoEvents();
                System.Threading.Thread.Sleep(40);
                IView view=null;
                try{
                    if(browser.GetCurrentView(ref id,out view)!=0||view==null)continue;
                    if(!Select(view,album,ref step))continue;
                    VerifyHandler(path);
                    if(elapsed.ElapsedMilliseconds>=timeout)break;
                    step="打开照片";
                    attempted=true;
                    int hr=view.InvokeVerbOnSelection("open");
                    if(hr!=0)throw new COMException("未接受打开请求。",hr);
                    return;
                }finally{Release(view);}
            }
            throw new TimeoutException();
        }catch(Exception e){
            throw new IOException("无弹窗浏览未完成（"+step+"，0x"+e.HResult.ToString("X8")+
                "）。\n可在安装面板选择「兼容试用」，或右键原件选择「连续浏览同目录实况 · 2.0」。",e);
        }
    }
    public void Dispose(){
        try{
            if(initialized){initialized=false;browser.Destroy();}
        }finally{
            Release(browser);browser=null;
            if(owner!=null){owner.Dispose();owner=null;}
        }
    }
}
}
