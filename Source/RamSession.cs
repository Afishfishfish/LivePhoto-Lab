using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace LivePhotoLab {
internal sealed class RamError:Exception {
    internal RamError(string msg):base(msg){}
}

// Each session owns only the MEMFS child it starts. The Photos process is independent.
internal sealed class RamSession:IDisposable {
    const string Missing="未找到 WinFsp 的 memfs-x64.exe。请到 https://winfsp.dev/rel/ 获取官方安装程序，选择安装 Developer（开发文件）。已安装时可用“修改”补选。";
    IntPtr job=IntPtr.Zero;
    Process child;
    string published,expected;
    int size;
    string marker;
    internal string MountPoint {get;private set;}
#if TRIAL21
    internal ITrialDrive StreamDrive;
    internal bool Alive {get{return StreamDrive!=null?StreamDrive.Online:child!=null&&!child.HasExited;}}
    const string NodeLimit="256";
#else
    internal bool Alive {get{return child!=null&&!child.HasExited;}}
    const string NodeLimit="32";
#endif
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateJobObject(IntPtr attr,string name);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetInformationJobObject(IntPtr job,int type,IntPtr data,uint size);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll",EntryPoint="GetVolumeInformationByHandleW",ExactSpelling=true,CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool Volume(SafeFileHandle file,StringBuilder vol,uint n,out uint serial,out uint max,out uint flags,StringBuilder fs,uint chars);

    internal static string Locate(){
        foreach(var special in new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles}){
            string root=Environment.GetFolderPath(special);
            if(root.Length==0)continue;
            string exe=Path.Combine(root,@"WinFsp\bin\memfs-x64.exe");
            if(File.Exists(exe))return exe;
        }
        throw new RamError(Missing);
    }
    void ConfigureJob(){
        if(!Environment.Is64BitProcess)throw new RamError("需要 Windows x64。");
        job=CreateJobObject(IntPtr.Zero,null);
        if(job==IntPtr.Zero)throw new RamError("无法创建本次会话。");
        // x64 JOBOBJECT_EXTENDED_LIMIT_INFORMATION, BasicLimitInformation.LimitFlags.
        byte[] data=new byte[144];
        Buffer.BlockCopy(BitConverter.GetBytes(0x2000),0,data,16,4);
        IntPtr p=Marshal.AllocHGlobal(data.Length);
        try{
            Marshal.Copy(data,0,p,data.Length);
            if(!SetInformationJobObject(job,9,p,(uint)data.Length))throw new RamError("无法配置会话退出回收。");
        }finally{Marshal.FreeHGlobal(p);}
    }
    internal void Mount(int bytes){
        string exe=Locate();
        Motion.Log("发现 WinFsp MEMFS  "+FileVersionInfo.GetVersionInfo(exe).FileVersion);
        string basePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LivePhotoLab","Ram20");
        Directory.CreateDirectory(basePath);
        if((File.GetAttributes(basePath)&FileAttributes.ReparsePoint)!=0||
           (File.GetAttributes(Path.GetDirectoryName(basePath))&FileAttributes.ReparsePoint)!=0)
            throw new RamError("挂载父目录是链接，请先检查本机目录。");
        MountPoint=Path.Combine(basePath,"View-"+Guid.NewGuid().ToString("N"));
        if(Directory.Exists(MountPoint)||File.Exists(MountPoint))throw new RamError("挂载点已被占用。");
        marker="LP"+Guid.NewGuid().ToString("N").Substring(0,5).ToUpperInvariant();
        int limit=16777216;
        while(limit<bytes&&limit<268435456)limit*=2;
        if(bytes>limit)throw new RamError("单张动态 JPG 超过 256 MiB。");
        ConfigureJob();
        var si=new ProcessStartInfo{FileName=exe,WorkingDirectory=Path.GetDirectoryName(exe),
            Arguments="-i -F "+marker+" -n "+NodeLimit+" -s "+limit+" -m \""+MountPoint+"\"",
            UseShellExecute=false,CreateNoWindow=true};
        child=Process.Start(si);
        if(child==null)throw new RamError("无法启动独立 MEMFS 进程。");
        if(!AssignProcessToJobObject(job,child.Handle)){
            if(!child.HasExited)child.Kill();
            throw new RamError("无法绑定会话生命周期，已停止本次空白内存卷。");
        }
        var t=Stopwatch.StartNew();
        while(t.ElapsedMilliseconds<12000){
            if(child.HasExited)throw new RamError("MEMFS 提前退出，返回 "+child.ExitCode+"。请检查 WinFsp 驱动与开发文件，以及本机用户目录是否在 NTFS 上。");
            if(Directory.Exists(MountPoint)&&(File.GetAttributes(MountPoint)&FileAttributes.ReparsePoint)!=0){
                Motion.Log("已发现独立目录挂载点。");return;
            }
            Thread.Sleep(100);
        }
        throw new RamError("等待 MEMFS 目录挂载超时，未写入照片。");
    }
    void Verify(FileStream s,bool verbose){
        uint serial,max,flags;
        var fs=new StringBuilder(128);
        if(!Volume(s.SafeFileHandle,null,0,out serial,out max,out flags,fs,128))
            throw new RamError("无法核验卷类型，Win32="+Marshal.GetLastWin32Error());
        string type=fs.ToString();
        if(verbose)Motion.Log("句柄核验  "+type+"  预期包含 "+marker);
        if(!Alive||type.IndexOf(marker,StringComparison.OrdinalIgnoreCase)<0)
            throw new RamError("未识别本次 MEMFS 专用标记，停止使用该卷。");
    }
    internal void Publish(string name,Motion.Picture image,bool selected=true){
        if(!Alive||name!=Path.GetFileName(name))throw new RamError("内存卷未就绪。");
        string file=Path.Combine(MountPoint,name);
        // No media bytes are sent until the open file handle is confirmed to be on this session's volume.
        using(var dst=new FileStream(file,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
            Verify(dst,true);
            dst.Write(image.Still,0,image.Still.Length);
            dst.Write(image.Movie,0,image.Movie.Length);
            dst.Flush();
        }
        string old=published,hash=expected;int length=size;
        published=file;expected=image.Hash;size=image.Length;
        VerifyPublished();
        if(!selected){published=old;expected=hash;size=length;}
        Motion.Log("预览文件完整性 OK，已关闭文件句柄。");
    }
    void VerifyPublished(){
        if(!Alive)throw new RamError("内存卷已退出");
        using(var input=new FileStream(published,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            Verify(input,false);
            if(input.Length!=size)throw new RamError("预览文件长度已改变");
            using(var sha=SHA256.Create()){
                string digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
                if(digest!=expected)throw new RamError("预览文件内容已改变");
            }
        }
    }
    internal string Probe(string what,bool pixels){
#if TRIAL21
        if(StreamDrive!=null)return StreamDrive.Stats;
#endif
        bool ignored;
        return Probe(what,pixels,out ignored);
    }
    internal string Probe(string what,bool pixels,out bool passed){
        passed=false;
        string result;
        try{
            VerifyPublished();
            passed=!pixels;
            result="内存卷在线，重新打开成功，完整文件 SHA256 一致";
        }catch(Exception e){
            result="重读失败 "+e.GetType().Name+" 0x"+e.HResult.ToString("X8")+(e is RamError?" "+e.Message:"");
            Motion.Log(what+"  "+result);return result;
        }
        if(pixels){
            try{
                using(var file=new FileStream(published,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    Verify(file,false);
                    var pic=new System.Windows.Media.Imaging.BitmapImage();
                    pic.BeginInit();
                    pic.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    pic.CreateOptions=System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
                    pic.DecodePixelWidth=128;pic.StreamSource=file;pic.EndInit();
                    if(pic.PixelHeight<=0||pic.PixelHeight>4096)throw new InvalidDataException();
                    int stride=checked((pic.PixelWidth*pic.Format.BitsPerPixel+7)/8);
                    var data=new byte[checked(stride*pic.PixelHeight)];
                    pic.CopyPixels(data,stride,0);
                }
                result+="，独立读取图像像素成功";
                passed=true;
            }catch(Exception exc){result+="，独立读取封面失败 0x"+exc.HResult.ToString("X8");}
        }
        Motion.Log(what+"  "+result);return result;
    }
    public void Dispose(){
#if TRIAL21
        if(StreamDrive!=null){StreamDrive.Dispose();StreamDrive=null;}
#endif
        if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}
        if(child!=null){
            try{Motion.Log(child.WaitForExit(4000)?"本次 MEMFS 进程已退出。":"仍在等待 MEMFS 结束。");}
            catch(InvalidOperationException){Motion.Log("无法继续查询已结束的内存卷进程。");}
            catch(System.ComponentModel.Win32Exception e){Motion.Log("等待内存卷退出失败 "+e.NativeErrorCode);}
            finally{child.Dispose();child=null;}
        }
        if(MountPoint!=null)Motion.Log("会话结束，挂载路径仍可访问="+Directory.Exists(MountPoint));
    }
}
}
