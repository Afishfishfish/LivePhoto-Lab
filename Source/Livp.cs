using System;
using System.IO;
using System.IO.Compression;
namespace LivePhotoLab {
internal sealed class Photo {
    internal byte[] Still, Movie;
    internal string ImageExt, VideoExt;
    internal const int MB=1048576;
    public static Photo Read(Stream input,bool coverOnly) {
        if(input.Length>256L*MB) throw new InvalidDataException("仅支持 256 MB 以内的文件。");
        CheckDirectory(input);
        Photo p=new Photo();
        using(var zip=new ZipArchive(input, ZipArchiveMode.Read,true)){
            if(zip.Entries.Count>128) throw new InvalidDataException("压缩包内条目过多。");
            ZipArchiveEntry img=null,vid=null;
            foreach(var e in zip.Entries){
                string n=e.FullName.Replace('\\','/').ToLowerInvariant();
                if(n.Contains("__macosx/")||n.StartsWith(".")||n.Contains("/.")||e.Length<12) continue;
                if(n.EndsWith(".heic")||n.EndsWith(".heif")||n.EndsWith(".jpeg")||n.EndsWith(".jpg")||n.EndsWith(".png")){
                    if(img==null||img.Length<e.Length)img=e;
                } else if(n.EndsWith(".mov")||n.EndsWith(".mp4")||n.EndsWith(".m4v")){
                    if(vid==null||vid.Length<e.Length)vid=e;
                }
            }
            if(img!=null) {
                p.Still=Bytes(img,48*MB);
                var b=p.Still;
                if(b[0]==255&&b[1]==216)p.ImageExt=".jpg";
                else if(b[0]==137&&b[1]==80&&b[2]==78&&b[3]==71)p.ImageExt=".png";
                else if(System.Text.Encoding.ASCII.GetString(b,4,4)=="ftyp")
                    p.ImageExt=img.Name.EndsWith(".heif",StringComparison.OrdinalIgnoreCase)?".heif":".heic";
                else throw new InvalidDataException("无法识别封面编码。");
            }
            if(!coverOnly&&vid!=null){
                p.Movie=Bytes(vid,192*MB);
                string tag=System.Text.Encoding.ASCII.GetString(p.Movie,4,4);
                if(tag!="ftyp"&&tag!="moov"&&tag!="mdat"&&tag!="wide"&&tag!="free")
                    throw new InvalidDataException("视频头无法识别。");
                p.VideoExt=Path.GetExtension(vid.Name).ToLowerInvariant();
            }
        }
        if(p.Movie==null&&p.Still==null) throw new InvalidDataException("没有可用的照片或视频，请确认是 ZIP 封装的 LIVP。");
        return p;
    }
    // Reject oversized or multi-volume central directories before expanding entries.
    static void CheckDirectory(Stream s){
        if(s.Length<22)throw new InvalidDataException("文件过短。");
        int n=(int)Math.Min(65557L,s.Length);
        s.Seek(-n,SeekOrigin.End);byte[] buf=new byte[n];int at=0;
        while(at<n){int r=s.Read(buf,at,n-at);if(r<=0)throw new EndOfStreamException();at+=r;}
        for(int i=n-22;i>=0;i--){
            if(BitConverter.ToUInt32(buf,i)!=0x06054b50u||i+22+BitConverter.ToUInt16(buf,i+20)!=n)continue;
            if(BitConverter.ToUInt32(buf,i+4)!=0||BitConverter.ToUInt16(buf,i+10)>128||
               BitConverter.ToUInt32(buf,i+12)>262144u)throw new InvalidDataException("暂不支持分卷、ZIP64 或过大目录。");
            s.Position=0;return;
        }
        throw new InvalidDataException("未找到标准 ZIP 目录，请确认文件完整。");
    }
    static byte[] Bytes(ZipArchiveEntry e,int max) {
        if(e.Length>max)throw new InvalidDataException("内部照片或视频过大。");
        using(Stream s=e.Open()){
            byte[] data=new byte[(int)e.Length]; int at=0;
            while(at<data.Length){int n=s.Read(data,at,data.Length-at);if(n<=0)throw new EndOfStreamException();at+=n;}
            if(s.ReadByte()!=-1)throw new InvalidDataException("解压长度不符。");
            return data;
        }
    }
    internal static Photo Load(string path) {
        using(var fs=File.OpenRead(path)) return Read(fs,false);
    }
}
}
