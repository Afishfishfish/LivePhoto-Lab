using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace LivePhotoLab {
internal static class Continuous {
    static string Library(){
        foreach(var root in new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles}){
            string folder=Environment.GetFolderPath(root);
            if(String.IsNullOrEmpty(folder))continue;
            string path=Path.Combine(folder,@"WinFsp\bin\winfsp-msil.dll");
            if(File.Exists(path))return path;
        }
        return null;
    }
    internal static bool Present{get{return Library()!=null;}}
    internal static bool Ready{get{
#if STREAM21
        return Present;
#else
        return false;
#endif
    }}
    internal static void Bind(){
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs args){
            var wanted=new AssemblyName(args.Name);
            if(!wanted.Name.StartsWith("winfsp",StringComparison.OrdinalIgnoreCase))return null;
            string path=Library();
            if(path==null||!AssemblyName.ReferenceMatchesDefinition(wanted,AssemblyName.GetAssemblyName(path)))return null;
            return Assembly.LoadFrom(path);
        };
    }
    // Keep external types out of Main, setup UI and the uninstaller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Start(Album album,string file,RamSession session){
#if STREAM21
        var drive=new ReadOnlyAlbum();
        session.StreamDrive=drive;
        drive.Start(album,file);
#else
        throw new IOException("请安装 WinFsp 并勾选 Developer，然后重新打开安装包。");
#endif
    }
    internal static void Preflight(){
        if(!Ready)throw new IOException("未启用 WinFsp 按需组件。安装 WinFsp（勾选 Developer）后请重新打开安装包。");
        using(var session=new RamSession())Start(new Album(),null,session);
    }
    internal static void Show(string file){
        var album=new Album{Quiet=true};
        using(var session=new RamSession())
        using(var view=new QuietAlbum()){
            try{Start(album,file,session);}
            catch(Exception ex){
                throw new IOException("按需浏览未能启动。"+ex.Message+"\n请试用右键菜单的「兼容浏览 · 2.1」。",ex);
            }
            view.Open(album);
            using(var watch=new PhotoWatch(session,album.Key,album.Selected,album))
                Application.Run(watch);
        }
    }
}
}
