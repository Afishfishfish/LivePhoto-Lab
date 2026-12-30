using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Windows.Media.Imaging;
using System.Windows.Forms;
using System.Globalization;
using System.Diagnostics;
using System.Security.Cryptography;
[assembly: AssemblyInformationalVersion("2.1.0-rc.1")]
[assembly: AssemblyTitle("LivePhoto Lab 2.1 RC1")]
[assembly: AssemblyFileVersion("2.1.0.10")]
[assembly: AssemblyVersion("2.1.0.10")]
namespace LivePhotoLab {
static class Motion {
    static readonly byte[] Prefix=Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0");
    const string Title="LivePhoto Lab 2.1 · 内存预览";
    static bool Has(byte[] b,int pos,byte[] tag){
        if(pos+tag.Length>b.Length)return false;
        for(int i=0;i<tag.Length;i++)if(b[pos+i]!=tag[i])return false;
        return true;
    }
    static byte[] Flatten(Photo p){
        using(var src=new MemoryStream(p.Still,false))
        using(var dst=new MemoryStream()){
            var dec=BitmapDecoder.Create(src,BitmapCreateOptions.None,BitmapCacheOption.None);
            var f=dec.Frames[0];
            if(f.PixelWidth<=0||f.PixelHeight<=0||(long)f.PixelWidth*f.PixelHeight>64000000)throw new InvalidDataException("静态图尺寸超限。");
            var rgb=new System.Windows.Media.Imaging.FormatConvertedBitmap(f,System.Windows.Media.PixelFormats.Bgr24,null,0);
            var enc=new JpegBitmapEncoder{QualityLevel=96};
            BitmapMetadata md=null;
            try{
                var original=f.Metadata as BitmapMetadata;
                if(original!=null){
                    var fresh=new BitmapMetadata("jpg");
                    if(p.ImageExt==".jpg"&&original.ContainsQuery("/app1/ifd/{ushort=274}")){
                        ushort orientation=Convert.ToUInt16(original.GetQuery("/app1/ifd/{ushort=274}"));
                        if(orientation>1&&orientation<=8)fresh.SetQuery("/app1/ifd/{ushort=274}",orientation);
                    }
                    md=fresh;
                    if(!String.IsNullOrEmpty(original.DateTaken))fresh.DateTaken=original.DateTaken;
                }
            }catch{}
            enc.Frames.Add(BitmapFrame.Create(rgb,null,md,null));enc.Save(dst);
            return dst.ToArray();
        }
    }
    static byte[] Metadata(int len,bool qt){
        string text;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Mode4.xml"))
        using(var reader=new StreamReader(stream,Encoding.UTF8))text=reader.ReadToEnd();
        text=text.Replace("@SIZE@",len.ToString(CultureInfo.InvariantCulture)).Replace("@MIME@",qt?"video/quicktime":"video/mp4");
        return Encoding.UTF8.GetBytes(text);
    }
    static void WritePhoto(BinaryWriter writer,byte[] img,byte[] meta){
        if(img.Length<12||img[0]!=255||img[1]!=216||img[img.Length-2]!=255||img[img.Length-1]!=217)
            throw new InvalidDataException("封面不是独立的常规 JPEG，已停止。");
        int off=2;
        writer.Write(img,0,2);
        while(off+4<img.Length&&img[off]==255&&img[off+1]>=224&&img[off+1]<=239){
            int n=2+img[off+2]*256+img[off+3];
            if(n<4||off+n>=img.Length)throw new InvalidDataException("JPEG 头损坏。");
            int marker=img[off+1];
            if(marker==226&&Has(img,off+4,Encoding.ASCII.GetBytes("MPF\0")))throw new InvalidDataException("封面含多图索引，已跳过，避免破坏原有索引。");
            bool xmp=marker==225&&(Has(img,off+4,Prefix)||Has(img,off+4,Encoding.ASCII.GetBytes("http://ns.adobe.com/xmp/extension/\0")));
            if(!xmp)writer.Write(img,off,n);
            off+=n;
        }
        int size=Prefix.Length+meta.Length+2;
        if(size>65535)throw new InvalidDataException("XMP 太长。");
        writer.Write((byte)255);writer.Write((byte)225);writer.Write((byte)(size>>8));writer.Write((byte)size);
        writer.Write(Prefix);writer.Write(meta);writer.Write(img,off,img.Length-off);
    }

    static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    static byte[] Cover(Photo p,byte[] xmp,bool original){
        using(var m=new MemoryStream()){
            using(var w=new BinaryWriter(m))WritePhoto(w,original?p.Still:Flatten(p),xmp);
            return m.ToArray();
        }
    }
    static string Hex(byte[] bytes){
        return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
    }
    static string Digest(byte[] a,byte[] b){
        using(var h=SHA256.Create()){
            h.TransformBlock(a,0,a.Length,a,0);h.TransformBlock(b,0,b.Length,b,0);
            h.TransformFinalBlock(new byte[0],0,0);
            return Hex(h.Hash);
        }
    }

    internal sealed class Picture {
        public byte[] Still,Movie;
        public string Hash;
        public int Length {get{return Still.Length+Movie.Length;}}
    }
    static Picture Pair(byte[] still,byte[] movie){
        return new Picture{Still=still,Movie=movie,Hash=Digest(still,movie)};
    }
    internal static bool Diagnostic;
    static readonly string sid=Guid.NewGuid().ToString("N").Substring(0,6);
    internal static void Log(string msg){
        if(!Diagnostic)return;
        try{File.AppendAllText(Path.Combine(Home,"Replay20.txt"),DateTime.Now.ToString("HH:mm:ss")+"  ["+sid+"] "+msg+Environment.NewLine,Encoding.UTF8);}catch{}
    }
    internal static Picture Original(Photo p){
        return Pair(EncodedCover(p,p.Movie.Length),p.Movie);
    }
    internal static byte[] EncodedCover(Photo p,int movieLength){
        bool rendered;
        bool qt=Encoding.ASCII.GetString(p.Movie,4,4)=="ftyp"?Encoding.ASCII.GetString(p.Movie,8,4)=="qt  ":p.VideoExt==".mov";
        byte[] xmp=Metadata(movieLength,qt);
        rendered=p.ImageExt!=".jpg";
        byte[] jpeg;
        try{jpeg=Cover(p,xmp,!rendered);}
        catch(InvalidDataException){
            if(rendered)throw;
            rendered=true;jpeg=Cover(p,xmp,false);
        }
        Log("原视频 "+(qt?"MOV":"MP4")+"，封面重新编码="+rendered);
        return jpeg;
    }
    // Reject mislabeled neighbors without decoding or re-encoding their pixels.
    internal static bool HeaderMatches(string ext,byte[] b){
        if(b.Length<12)return false;
        string tag=Encoding.ASCII.GetString(b,0,12);
        switch(ext){
            case ".jpg":case ".jpeg":case ".jpe":return b[0]==255&&b[1]==216&&b[2]==255;
            case ".png":return Has(b,0,new byte[]{137,80,78,71,13,10,26,10});
            case ".webp":return tag.Substring(0,4)=="RIFF"&&tag.Substring(8)=="WEBP";
            case ".gif":return tag.Substring(0,6)=="GIF87a"||tag.Substring(0,6)=="GIF89a";
            case ".bmp":return tag.Substring(0,2)=="BM";
            case ".tif":case ".tiff":return tag.Substring(0,4)=="II*\0"||tag.Substring(0,4)=="MM\0*";
            case ".heic":case ".heif":case ".avif":return tag.Substring(4,4)=="ftyp";
            default:return false;
        }
    }
    internal static Picture ReadPreview(string file,int remaining=Album.Budget){
        if(Album.IsLivp(file)){
            Photo source=Photo.Load(file);
            if(source.Still==null||source.Movie==null)throw new InvalidDataException("原包内需要同时有图片和视频。");
            Log("输入 "+source.ImageExt+" / "+source.VideoExt);
            return Original(source);
        }
        if(!Album.IsStill(file))throw new InvalidDataException("不支持此图片格式。");
        using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var reader=new BinaryReader(input)){
            long count=input.Length;
            if(count>Album.Budget)throw new InvalidDataException("普通照片超过 128 MiB。");
            byte[] head=reader.ReadBytes(12);
            if(!HeaderMatches(Path.GetExtension(file).ToLowerInvariant(),head))
                throw new InvalidDataException("图片格式和扩展名不匹配。");
            // An intact still outside this page's budget belongs to the next page.
            if(count>remaining)return null;
            input.Position=0;
            byte[] raw=reader.ReadBytes((int)count);
            if(raw.Length!=count)throw new EndOfStreamException();
            return Pair(raw,new byte[0]);
        }
    }
    static string Publish(RamSession session,Picture image){
        string name="MVIMG_"+Guid.NewGuid().ToString("N").Substring(0,12)+".MP.jpg";
        Log("封面字节="+image.Still.Length+" 视频字节="+image.Movie.Length);
        session.Mount(image.Length);
        session.Publish(name,image);
        return Path.Combine(session.MountPoint,name);
    }
    static string Other(string route){
        if(route=="class")return PhotoShell.IsDefault()?"default":null;
        return "class";
    }
    static bool Launch(string path,string method){
        if(method==null)return false;
        Log("启动 "+method);
        try{
            PhotoShell.Open(path,method);
            Log("文件打开请求已提交 "+method);
            return true;
        }catch(Exception ex){
            Log("启动失败 "+method+" "+ex.GetType().Name+" 0x"+ex.HResult.ToString("X8"));
            return false;
        }
    }
    internal static Picture CheckSample(){
        Photo src;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Test.livp"))
        using(var payload=new MemoryStream()){
            stream.CopyTo(payload); payload.Position=0;
            src=Photo.Read(payload,false);
        }
        Picture sample=Original(src);
        if(sample.Hash!="2655a04c2df64c2f2ca8146b95d6a7777de588a71ef23da1f1dc14614f62ec78")
            throw new IOException("合成样片与参考结果不一致。请重新解压安装包。");
        return sample;
    }
    internal static void Preflight(){
        Continuous.Preflight();
        Picture sample=CheckSample();
        using(var session=new RamSession()){
            Publish(session,sample);
            bool passed;
            string status=session.Probe("预检",true,out passed);
            if(!passed)throw new IOException(status);
        }
    }
    // The plain file argument is the existing Windows association, including Beta installs.
    internal static bool UseAlbum(string action,bool local,bool defaultPhotos){
        if(action=="--quiet"||action=="--quiet-prev"||action=="--quiet-next"||
           action=="--browse"||action=="--folder"||action=="--browse-next"||action=="--browse-prev")return true;
        return action==""&&local&&defaultPhotos;
    }
    internal static bool QuietRoute(string action){
        return action==""||action=="--quiet"||action=="--quiet-prev"||action=="--quiet-next";
    }
    internal static bool CanReadNeighbors(string path){
        try{
            if(path.StartsWith(@"\\",StringComparison.Ordinal))return false;
            DriveType drive=new DriveInfo(Path.GetPathRoot(path)).DriveType;
            if(drive!=DriveType.Fixed&&drive!=DriveType.Removable&&drive!=DriveType.Ram)return false;
            const FileAttributes skip=FileAttributes.Offline|FileAttributes.Hidden|
                FileAttributes.System|FileAttributes.ReparsePoint;
            return (File.GetAttributes(path)&skip)==0&&
                (File.GetAttributes(Path.GetDirectoryName(path))&skip)==0;
        }catch(Exception){return false;}
    }
    static void Open(Picture image,string preferred,bool manual,string group,bool selectOnly,bool automatic,int direction,bool quiet){
        string route=manual?"manual":preferred;
        using(var session=new RamSession())
        using(var background=new QuietAlbum()){
            Album album=group==null?null:new Album{Quiet=quiet};
            string path=null;
            if(album!=null){
                try{path=album.Publish(session,group,image,direction);}
                catch(Exception error){
                    // If listing the parent is denied, the selected file may still be readable.
                    // After a mount is created always propagate failures, never start a second session.
                    if(!automatic||session.MountPoint!=null||
                       !(error is IOException||error is UnauthorizedAccessException||
                         error is System.Security.SecurityException))throw;
                    album=null;
                }
            }
            if(album==null)path=Publish(session,image);
            GC.Collect();
            if(album!=null&&(album.Paths.Count>1||selectOnly||Album.IsStill(group))){
                if(quiet)background.Open(album);
                else if(!ExplorerAlbum.Open(album,selectOnly))
                    MessageBox.Show("已在资源管理器选中内存相册中的起始照片。\n请在该文件夹双击选中的图片。若该格式默认应用不同，请右键选择「打开方式 → 照片」。\n只打开一张，再在照片里使用左右键。",Title);
            }else if(!Launch(path,route)){
                if(route=="manual")throw new RamError("无法启动资源管理器。");
                route=Other(route);
                if(!Launch(path,route)){
                    if(quiet)throw new RamError("微软「照片」未接受请求，请改用右键「兼容浏览 · 2.1」。");
                    route="manual";PhotoShell.Open(path,route);
                }
            }
            if(route=="manual"&&!manual)
                MessageBox.Show("自动打开未成功。请右键单击资源管理器中选中的 JPG，选择「打开方式 → 照片」。",Title);
            using(var watch=new PhotoWatch(session,album==null?Path.GetFileNameWithoutExtension(path):album.Key,path,album)){
                Application.Run(watch);
            }
        }
    }
    [STAThread]static int Main(string[] args){
        Application.EnableVisualStyles();
        Continuous.Bind();
        string arg=args.Length>0?args[0]:"";
        bool setup=(args.Length==1&&arg=="--setup")||
            (args.Length==0&&String.Equals(Path.GetFileName(Application.ExecutablePath),"Setup21.exe",StringComparison.OrdinalIgnoreCase));
        if(setup){
            int rc=Install.Run("--setup");
            if(rc!=24&&rc!=25&&rc!=26)return rc;
            arg=rc==24?"--quiet":rc==25?"--folder":"--browse";args=new[]{arg};
        }
        if(args.Length==1&&arg=="--verify-installed"){
            try{CheckSample();ThumbnailSetup.Payload();Continuous.Preflight();return 0;}
            catch(Exception){return 2;}
        }
        if(args.Length==1&&arg=="--verify"){
            try{CheckSample();ThumbnailSetup.Payload();return 0;}catch{return 2;}
        }
        if(args.Length==1&&(arg=="--check"||arg=="--remove"))return Install.Run(arg);
        if(args.Length==1&&(arg=="--thumb-install"||arg=="--thumb-remove"))return ThumbnailSetup.Run(args);
        bool manual=arg=="--manual",browse=UseAlbum(arg,false,false),extract=arg=="--extract";
        Diagnostic=manual||arg=="--open";
        try{
            string file;
            int index=(Diagnostic||browse||extract||arg=="--single")?1:0;
            Log("LivePhoto Lab 2.1 "+(manual?"manual":"open"));
            if(args.Length==index){
                using(var d=new OpenFileDialog{Title=browse?"选择一张本地照片（建议 Demo 中的 12.livp）":"用微软照片打开实况照片",Filter=browse?Album.Filter:"实况照片|*.livp"}){
                    if(d.ShowDialog()!=DialogResult.OK)return 0;
                    file=d.FileName;
                }
            }else if(args.Length==index+1)file=Path.GetFullPath(args[index]);
            else throw new IOException("一次请选择一张 LIVP。");
            if(!(Album.IsLivp(file)||(browse&&Album.IsStill(file)))||!File.Exists(file))
                throw new IOException(browse?"请选择支持的本地照片。":"请选择本地 .livp 原件。");
            if(extract){Extract.Run(file);return 0;}
            string preferred=PhotoShell.Preferred();
            bool automatic=index==0;
            bool grouped=UseAlbum(automatic?"":arg,automatic&&CanReadNeighbors(file),preferred=="default");
            int direction=(arg=="--browse-next"||arg=="--quiet-next")?1:
                (arg=="--browse-prev"||arg=="--quiet-prev")?-1:0;
            if(grouped&&direction==0&&(automatic||arg=="--quiet")&&CanReadNeighbors(file)){
                if(!Continuous.Ready)
                    throw new IOException("当前缺少 WinFsp 按需组件，请重新运行 2.1 安装包检查。可右键选择单张或兼容浏览。");
                Continuous.Show(file);
                return 0;
            }
            if(arg=="--quiet")throw new IOException("请选择普通本地文件，避开网络路径、脱机文件和目录链接。");
            Picture image=ReadPreview(file);
            Open(image,preferred,manual,grouped?file:null,arg=="--folder",automatic,direction,QuietRoute(automatic?"":arg));
            return 0;
        }catch(OperationCanceledException){Log("用户结束测试");return 0;}
        catch(Exception ex){
            Log("错误 "+ex.GetType().Name+" 0x"+ex.HResult.ToString("X8")+" "+(ex is RamError?ex.Message:""));
            MessageBox.Show(extract?ex.Message:ex.Message+"\n\n已停止，不会改用硬盘缓存。"+(Diagnostic?"\n诊断记录在解压目录 Replay20.txt。":""),
                Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
}
