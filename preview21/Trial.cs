using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace LivePhotoLab {
internal static class Trial {
    const string Title="LivePhoto Lab 2.1 Beta 1";
    static void Check(bool value){if(!value)throw new InvalidDataException("缓存或样片检查失败。");}
    static void Test(){
        var album=new Album();
        for(int i=0;i<2000;i++)album.Paths.Add(album.PreviewName("样片.livp",i,@"C:\Album"));
        string[] actual=album.Paths.ToArray();Array.Reverse(actual);
        Check(QuietAlbum.FindStart(album.Paths,album.Paths[12],actual)==1987);
        Check(String.CompareOrdinal(album.Paths[99],album.Paths[100])<0);
        actual[0]=actual[1];Check(QuietAlbum.FindStart(album.Paths,album.Paths[12],actual)<0);
        var a=Snapshot.Scan(Path.GetFullPath(@"Demo\12.livp"));
        var b=Snapshot.Scan(Path.GetFullPath(@"Demo\13.livp"));
        var c=Snapshot.Scan(Path.GetFullPath(@"Demo\11.jpg"));
        var p=Motion.ReadPreview(a.Source);Check(p.Length==a.Size);
        var cache=new AlbumCache(Math.Max(a.Size,b.Size));
        IntPtr buffer=Marshal.AllocHGlobal(32);
        try{
            Check(cache.Copy(a,(ulong)p.Still.Length-1,3,buffer)==3);
            Check(Marshal.ReadByte(buffer)==p.Still[p.Still.Length-1]&&Marshal.ReadByte(buffer,1)==p.Movie[0]);
            Check(cache.Copy(a,(ulong)a.Size-1,32,buffer)==1&&Marshal.ReadByte(buffer)==p.Movie[p.Movie.Length-1]);
            Check(cache.Copy(a,(ulong)a.Size,32,buffer)==0&&cache.Loads==1);
            Check(cache.Copy(b,0,12,buffer)==12&&cache.Count==1);
            Check(cache.Copy(a,0,12,buffer)==12&&cache.Loads==3);
            Check(cache.Copy(c,0,12,buffer)==12&&Marshal.ReadByte(buffer)==255);
            cache.Clear();Check(cache.Count==0);
        }finally{Marshal.FreeHGlobal(buffer);}
        Console.WriteLine("[OK] 2000-name selection, offset, EOF, eviction and reverse reads.");
    }
#if STREAM21
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Stream(Album album,string file,RamSession session){
        var drive=new ReadOnlyAlbum();
        session.StreamDrive=drive;
        drive.Start(album,file);
    }
    static Assembly Resolve(object sender,ResolveEventArgs e){
        string name=new AssemblyName(e.Name).Name;
        if(!name.StartsWith("winfsp",StringComparison.OrdinalIgnoreCase))return null;
        string path=Environment.GetEnvironmentVariable("LP21_API");
        if(String.IsNullOrEmpty(path)||!File.Exists(path)||
            !String.Equals(AssemblyName.GetAssemblyName(path).Name,name,StringComparison.OrdinalIgnoreCase))return null;
        return Assembly.LoadFrom(path);
    }
#endif
    static void Show(string file,bool stream,int direction,bool onlyCheck){
        var album=new Album{Quiet=true};
        using(var ram=new RamSession())
        using(var shell=new QuietAlbum()){
#if STREAM21
            if(stream){
                Console.WriteLine("[STREAM] On-demand preview / 128 MiB cache target");
                Stream(album,file,ram);
            }else
#endif
            {
                Console.WriteLine("[MEMFS] Preloaded fallback / up to 128 files per group");
                album.Publish(ram,file,Motion.ReadPreview(file),direction);
            }
            Console.WriteLine("Ready: {0} files, skipped: {1}",album.Paths.Count,album.Skipped);
            if(onlyCheck){
                Check(album.Paths.Count==30);
                foreach(int index in new int[]{0,10,11,12,13,23,24,29,12,11}){
                    string path=album.Paths[index];
                    string original=Directory.GetFiles(Path.GetDirectoryName(file),(index+1).ToString("D2")+".*")[0];
                    var p=Motion.ReadPreview(original);
                    using(var input=File.OpenRead(path))
                    using(var sha=System.Security.Cryptography.SHA256.Create()){
                        Check(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()==p.Hash);
                    }
                }
                Console.WriteLine("[OK] 30 mounted, 10 content checks including 12/13 and 24/25.");
                return;
            }
            shell.Open(album);
            Console.WriteLine("Use LEFT / RIGHT in Photos. Close Photos to release. Leave this console open.");
            using(var watch=new PhotoWatch(ram,album.Key,album.Selected,album))Application.Run(watch);
        }
    }
    [STAThread]static int Main(string[] args){
        Application.EnableVisualStyles();
        try{
            bool stream=false;
#if STREAM21
            AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
            stream=true;
#endif
            string mode=args.Length==0?"demo":args[0];
            if(mode=="test"||mode=="check"||mode=="demo")Test();
            if(mode=="test")return 0;
            int dir=mode=="--quiet-prev"?-1:mode=="--quiet-next"?1:0;
            if(dir!=0||mode=="batch")stream=false;
            string path=Path.GetFullPath(@"Demo\12.livp");
            if(dir!=0&&args.Length==2)path=Path.GetFullPath(args[1]);
            else if(mode=="pick"||mode=="batch"){
                using(var picker=new OpenFileDialog{Title="选择一张本地 LIVP 或照片",Filter=Album.Filter,RestoreDirectory=true}){
                    if(picker.ShowDialog()!=DialogResult.OK)return 0;
                    path=picker.FileName;
                }
            }else if(File.Exists(mode))path=Path.GetFullPath(mode);
            if(!Album.IsStill(path)&&!Album.IsLivp(path))throw new IOException("不支持这个文件。");
            if(!Motion.CanReadNeighbors(path))throw new IOException("请使用本地普通目录，避开云端占位符、链接和网络盘。");
            string ext=Album.IsLivp(path)?".jpg":Path.GetExtension(path);
            if(mode!="check"&&!PhotoShell.IsDefault(ext))throw new IOException("请将 "+ext+" 默认打开方式设为微软「照片」，不要改 .livp 的关联。");
            Show(path,stream,dir,mode=="check");
            return 0;
        }catch(Exception e){
            Console.WriteLine("[FAIL] "+e.GetType().Name+" 0x"+e.HResult.ToString("X8"));
            Console.WriteLine(e.Message);
            Exception inner=e.InnerException;
            while(inner!=null){Console.WriteLine(inner.Message);inner=inner.InnerException;}
            if(args.Length==0||args[0]!="check")MessageBox.Show(e.Message+"\n\n请保留控制台报错。可单独运行 03-MEMFS.cmd 测试兼容预载。",Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
}
