using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
namespace LivePhotoLab {
static class PhotoShell {
    const string Id="Microsoft.Windows.Photos_8wekyb3d8bbwe!App";
    const string Common="AppX43hnxtbyyps62jhe9sqpdzxn1790zetc";
    static string Value(RegistryKey root,string key,string name){
        try{using(var k=root.OpenSubKey(key,false))return k==null?"":k.GetValue(name,"") as string??"";}
        catch(Exception){return "";}
    }
    static bool IsPhotos(string p){
        if(String.IsNullOrEmpty(p)||!Regex.IsMatch(p,@"\A[Aa][Pp][Pp][Xx][a-zA-Z0-9]{16,80}\z"))return false;
        foreach(string sub in new[]{@"\Application",@"\Shell\open",@"\Shell\open\command",""}){
            string id=Value(Registry.ClassesRoot,p+sub,"AppUserModelID");
            if(id.Length>0)return String.Equals(id,Id,StringComparison.OrdinalIgnoreCase);
        }
        string pkg=Value(Registry.ClassesRoot,p+@"\Shell\open","PackageId");
        return Regex.IsMatch(pkg,@"\AMicrosoft\.Windows\.Photos_[0-9.]+_(x64|neutral|x86|arm64)__8wekyb3d8bbwe\z",RegexOptions.IgnoreCase);
    }
    static string FindPhotoClass(){
        const string ext=@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.jpg";
        string p=Value(Registry.CurrentUser,ext+@"\UserChoice","ProgId");
        if(IsPhotos(p))return p;
        foreach(RegistryKey root in new[]{Registry.ClassesRoot,Registry.CurrentUser}){
            try{
                string key=root==Registry.ClassesRoot?@".jpg\OpenWithProgids":ext+@"\OpenWithProgids";
                using(var k=root.OpenSubKey(key,false)){
                    if(k!=null)foreach(string name in k.GetValueNames())if(IsPhotos(name))return name;
                }
            }catch(Exception){}
        }
        const string prior="AppX4mntx4h978m1v9gtzv0ewksfd6pmwsre";
        if(IsPhotos(prior))return prior;
        if(IsPhotos(Common))return Common;
        return null;
    }

    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct ShellInfo {
        public int size;
        public uint mask;
        public IntPtr hwnd;
        public string verb,file,parameters,directory;
        public int show;
        public IntPtr instance,pidl;
        public string lpClass;
        public IntPtr hkey;
        public uint hotKey;
        public IntPtr icon,process;
    }
    [DllImport("shell32.dll",EntryPoint="ShellExecuteExW",ExactSpelling=true,SetLastError=true,CharSet=CharSet.Unicode)]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool Execute(ref ShellInfo info);
    [DllImport("shlwapi.dll",EntryPoint="AssocQueryStringW",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int Query(uint flags,uint what,string suffix,string verb,StringBuilder result,ref uint chars);
    internal static bool Available(){return IsDefault()||FindPhotoClass()!=null;}
    internal static string Handler(string ext,uint what){
        var text=new StringBuilder(4096);
        uint n=(uint)text.Capacity;
        return Query(0,what,ext,null,text,ref n)==0?text.ToString():"";
    }
    internal static bool IsDefault(string extension=".jpg"){
        try{
            var text=new StringBuilder(512);
            uint n=(uint)text.Capacity;
            return Query(0,20,extension,null,text,ref n)==0&&IsPhotos(text.ToString());
        }catch{return false;}
    }
    internal static string Preferred(){
        bool current=IsDefault();
        Motion.Log("默认 JPG 程序核实为微软照片="+current+"，可定位照片文件类="+(FindPhotoClass()!=null));
        return current?"default":"class";
    }
    internal static void Open(string path,string method){
        path=Path.GetFullPath(path);
        if(!File.Exists(path)||!(method=="manual"&&Album.IsStill(path))&&
           !path.EndsWith(".MP.jpg",StringComparison.OrdinalIgnoreCase))throw new IOException("内存预览不可用。");
        if(method=="manual"){
            using(var child=Process.Start(new ProcessStartInfo{
                FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                Arguments="/select,\""+path+"\"",UseShellExecute=false})){}
            return;
        }
        var info=new ShellInfo{size=Marshal.SizeOf(typeof(ShellInfo)),mask=0x500,file=path,show=1};
        if(info.size!=112)throw new InvalidOperationException("需要 x64 运行环境。");
        if(method=="class"){
            string id=FindPhotoClass();
            if(!IsPhotos(id))throw new InvalidOperationException("未找到可核实的微软照片 JPG 文件类。");
            info.mask|=1;
            info.verb="open";info.lpClass=id;
        }else if(method=="default"){
            if(!IsDefault())throw new InvalidOperationException("JPG 默认应用未核实为微软照片。");
            // Ask the Shell to apply the file's default action.
        }else throw new InvalidOperationException("无效的打开方式。");
        if(!Execute(ref info))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
}
}
