using System;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

// Separate, elevated worker. No shell activation, user-supplied paths, or logs here.
// Payload is embedded, checked before installation and written with CreateNew.
namespace LivePhotoLab {
internal static class ThumbnailSetup {
    const string Id="{B90BE32F-B4AA-4094-B65F-63DD5591CB22}";
    const string T=@"\ShellEx\{E357FCCD-A995-4576-B01F-234630154E96}";
    const string Class=@"SOFTWARE\Classes\CLSID\"+Id;
    const string Server=Class+@"\InprocServer32";
    const string State=@"SOFTWARE\LivePhotoLab.Thumb20";
    const string Hash="7B7E6D33CD4CACA521B7422FF453D0E850AF05A6A26B99A8D9B1D41613F24052";
    static readonly string[] Associations={
        @"SOFTWARE\Classes\.livp"+T,
        @"SOFTWARE\Classes\LivePhotoLab.Photos.20"+T,
        @"SOFTWARE\Classes\SystemFileAssociations\.livp"+T
    };
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"LivePhotoLab-Thumb20");
    static readonly string FileName=Path.Combine(Folder,"LivpThumb02.dll");
    static RegistryKey Root;
    static string Digest(byte[] b){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");
    }
    internal static byte[] Payload(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Lab.Native")){
            if(s==null||s.Length!=10752)throw new IOException("组件长度不符。");
            using(var m=new MemoryStream()){
                s.CopyTo(m);byte[] b=m.ToArray();
                if(Digest(b)!=Hash)throw new IOException("组件校验失败。");
                return b;
            }
        }
    }
    static object Read(string path,string name){
        using(var k=Root.OpenSubKey(path))return k==null?null:k.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
    }
    static void Put(string path,string name,string value){
        using(var k=Root.CreateSubKey(path)){
            if(k.GetValue(name)!=null)throw new IOException("发现现有注册项，已停止写入。");
            k.SetValue(name,value,RegistryValueKind.String);
        }
    }
    static void Prune(string path){
        using(var k=Root.OpenSubKey(path)){
            if(k==null||k.ValueCount!=0||k.SubKeyCount!=0)return;
        }
        Root.DeleteSubKey(path,false);
    }
    static void Clear(string path,string name,string owned){
        using(var k=Root.OpenSubKey(path,true)){
            if(k!=null&&Object.Equals(k.GetValue(name),owned))k.DeleteValue(name,false);
        }
        Prune(path);
    }
    static void VerifyDirectory(){
        if((File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("组件目录是重解析点，已停止。");
    }
    static void Remove(){
        if(!Object.Equals(Read(State,"OwnedPath"),FileName))return;
        foreach(string k in Associations)Clear(k,"",Id);
        if(Object.Equals(Read(Server,""),FileName)){
            Clear(Server,"ThreadingModel","Apartment");
            Clear(Server,"",FileName);
            Prune(Class);
        }
        if(Directory.Exists(Folder)){
            VerifyDirectory();
            if(File.Exists(FileName)){
                if((File.GetAttributes(FileName)&FileAttributes.ReparsePoint)!=0||
                    new FileInfo(FileName).Length!=10752||Digest(File.ReadAllBytes(FileName))!=Hash)
                    throw new IOException("组件文件已改变，未删除文件。");
                File.Delete(FileName);
            }
            if(Directory.GetFileSystemEntries(Folder).Length==0)Directory.Delete(Folder,false);
        }
        Clear(State,"OwnedPath",FileName);
    }
    static void Apply(){
        byte[] payload=Payload();
        using(var k=Root.OpenSubKey(State))if(k!=null)throw new IOException("已有 2.0 缩略图记录，请先检查或移除组件。");
        using(var k=Root.OpenSubKey(Class))if(k!=null)throw new IOException("该机器已有相同组件类，未覆盖。");
        foreach(string k in Associations)if(Read(k,"")!=null)throw new IOException("发现已有的整机缩略图处理器，未覆盖。");
        if(Directory.Exists(Folder)||File.Exists(Folder))throw new IOException("安装目录已有文件，未覆盖。");
        var security=new DirectorySecurity();
        security.SetAccessRuleProtection(true,false);
        foreach(WellKnownSidType type in new[]{WellKnownSidType.BuiltinAdministratorsSid,WellKnownSidType.LocalSystemSid,WellKnownSidType.BuiltinUsersSid}){
            var access=type==WellKnownSidType.BuiltinUsersSid?FileSystemRights.ReadAndExecute:FileSystemRights.FullControl;
            security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(type,null),access,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
        }
        security.SetOwner(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null));
        Directory.CreateDirectory(Folder,security);
        try{
            VerifyDirectory();
            Put(State,"OwnedPath",FileName);
            using(var f=new FileStream(FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(payload,0,payload.Length);
            if(Digest(File.ReadAllBytes(FileName))!=Hash)throw new IOException("写入后的组件校验失败。");
            Put(Server,"",FileName);
            Put(Server,"ThreadingModel","Apartment");
            foreach(string k in Associations)Put(k,"",Id);
        }catch{
            Remove();
            throw;
        }
    }
    internal static bool Owned(){
        using(var k=Registry.LocalMachine.OpenSubKey(State))return k!=null&&Object.Equals(k.GetValue("OwnedPath"),FileName);
    }
    internal static int Run(string[] args){
        try{
            if(args.Length!=1||!Environment.Is64BitProcess||(args[0]!="--thumb-install"&&args[0]!="--thumb-remove"))return 3;
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))return 4;
            using(var machine=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64)){
                Root=machine;
                if(args[0]=="--thumb-install")Apply();else Remove();
            }
            return 0;
        }catch(Exception ex){
            MessageBox.Show(ex.Message+"\n错误码 0x"+ex.HResult.ToString("X8"),"LivePhoto Lab 2.0",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
}
