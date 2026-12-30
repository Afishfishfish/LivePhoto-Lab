using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace LivePhotoLab {
internal interface IAlbumDrive:IDisposable {
    bool Online {get;}
    string Stats {get;}
}
internal sealed class Snapshot {
    internal string Source,Name;
    internal Motion.Picture Sample;
    internal int Size,Index;
    internal long Stamp,Stored;
    internal void Validate(){
        var file=new FileInfo(Source);
        if(!file.Exists||file.Length!=Stored||file.LastWriteTimeUtc.Ticks!=Stamp||
           !Motion.CanReadNeighbors(Source))throw new IOException("文件被更改或已脱机，请重新打开。");
    }
    internal static Snapshot Scan(string path){
        var info=new FileInfo(path);
        var node=new Snapshot{Source=path,Stored=info.Length,Stamp=info.LastWriteTimeUtc.Ticks};
        node.Validate();
        using(var file=File.OpenRead(path)){
            if(Album.IsLivp(path))node.Size=Photo.PreviewLength(file);
            else{
                if(file.Length>Album.Budget||file.Length<12)throw new InvalidDataException();
                byte[] header=new BinaryReader(file).ReadBytes(12);
                if(!Motion.HeaderMatches(Path.GetExtension(path).ToLowerInvariant(),header))throw new InvalidDataException();
                node.Size=(int)file.Length;
            }
        }
        node.Validate();
        return node;
    }
}
// The lock also limits concurrent decoding. Directory queries never enter the cache.
internal sealed class AlbumCache {
    readonly Dictionary<Snapshot,Motion.Picture> data=new Dictionary<Snapshot,Motion.Picture>();
    readonly LinkedList<Snapshot> order=new LinkedList<Snapshot>();
    readonly int budget;
    int used,loads,evicted;
    internal AlbumCache(int capacity){budget=capacity;}
    internal int Errors;
    internal string Stats{get{lock(data){
        return "缓存 "+data.Count+" 张 / "+(used/1048576.0).ToString("0.0")+" MiB · 加载 "+loads+" · 释放 "+evicted+" · 错误 "+Errors;
    }}}
    internal int Count{get{lock(data){return data.Count;}}}
    internal int Loads{get{lock(data){return loads;}}}
    internal void Clear(){lock(data){order.Clear();data.Clear();used=0;}}
    Motion.Picture Load(Snapshot key){
        Motion.Picture p;
        if(data.TryGetValue(key,out p)){order.Remove(key);order.AddLast(key);return p;}
        if(key.Sample!=null)return key.Sample;
        key.Validate();
        while(order.Count!=0&&used>budget-key.Size){
            Snapshot victim=order.First.Value;
            used-=data[victim].Length;data.Remove(victim);order.RemoveFirst();evicted++;
        }
        p=Motion.ReadPreview(key.Source);
        key.Validate();
        if(p.Length!=key.Size)throw new InvalidDataException("预览大小变化。");
        data.Add(key,p);order.AddLast(key);used+=p.Length;loads++;
        return p;
    }
    internal int Copy(Snapshot key,ulong offset,uint length,IntPtr target){
        if(offset>=(ulong)key.Size||length==0)return 0;
        lock(data){
            var p=Load(key);
            int start=(int)offset,bytes=(int)Math.Min((long)length,key.Size-start);
            int first=Math.Min(bytes,Math.Max(0,p.Still.Length-start));
            if(first>0)Marshal.Copy(p.Still,start,target,first);
            if(first<bytes)Marshal.Copy(p.Movie,start+first-p.Still.Length,IntPtr.Add(target,first),bytes-first);
            return bytes;
        }
    }
}
}
