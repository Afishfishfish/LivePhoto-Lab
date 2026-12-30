#if STREAM21
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using Fsp;
using VInfo=Fsp.Interop.VolumeInfo;
using FInfo=Fsp.Interop.FileInfo;
namespace LivePhotoLab {
internal sealed class ReadOnlyAlbum:FileSystemBase,IAlbumDrive {
    const int Missing=unchecked((int)0xc0000034),Eof=unchecked((int)0xc0000011);
    const int BadRead=unchecked((int)0xc000009c),Denied=unchecked((int)0xc0000022);
    readonly Dictionary<string,Snapshot> lookup=new Dictionary<string,Snapshot>(StringComparer.OrdinalIgnoreCase);
    readonly List<Snapshot> items=new List<Snapshot>();
    readonly Snapshot root=new Snapshot{Name="",Index=0};
    readonly AlbumCache cache=new AlbumCache(128*Photo.MB);
    readonly ulong now=(ulong)DateTime.UtcNow.ToFileTimeUtc();
    readonly byte[] acl;
    FileSystemHost host;
    string mount;
    ulong total;
    public bool Online{get{return host!=null&&Directory.Exists(mount);}}
    public string Stats{get{return cache.Stats;}}
    internal ReadOnlyAlbum(){
        string sid;
        using(var me=WindowsIdentity.GetCurrent())sid=me.User.Value;
        var sd=new RawSecurityDescriptor("O:"+sid+"G:SYD:P(A;;FRFX;;;"+sid+")(A;;FRFX;;;SY)");
        acl=new byte[sd.BinaryLength];sd.GetBinaryForm(acl,0);
        lookup.Add(@"\",root);
    }
    internal void Start(Album album,string selected){
        string parent=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LivePhotoLab");
        Directory.CreateDirectory(parent);
        if((File.GetAttributes(parent)&FileAttributes.ReparsePoint)!=0)throw new IOException("不能在链接目录中挂载。");
        mount=Path.Combine(parent,"Album21-"+Guid.NewGuid().ToString("N"));
        if(File.Exists(mount)||Directory.Exists(mount))throw new IOException("挂载点已在使用。");
        if(selected==null){
            var sample=Motion.CheckSample();
            var item=new Snapshot{Sample=sample,Name="MVIMG_01_Sample.MP.jpg",Index=1,Size=sample.Length};
            items.Add(item);lookup.Add(@"\"+item.Name,item);
            total=(ulong)sample.Length;album.Selected=Path.Combine(mount,item.Name);
        }else{
            foreach(string file in Album.Files(selected)){
                Snapshot entry;
                try{entry=Snapshot.Scan(file);}
                catch(Exception e){
                    if(file==selected||e is OutOfMemoryException)throw;
                    album.Skipped++;continue;
                }
                entry.Index=items.Count+1;
                entry.Name=album.PreviewName(file,items.Count,mount);
                string path=Path.Combine(mount,entry.Name);
                album.Positions.Add(entry.Name.Substring(0,entry.Name.LastIndexOf(album.Key,StringComparison.Ordinal)+album.Key.Length),items.Count);
                items.Add(entry);lookup.Add(@"\"+entry.Name,entry);album.Paths.Add(path);
                total+=((ulong)entry.Size+4095UL)&~4095UL;
                if(file==selected)album.Selected=path;
            }
        }
        if(album.Selected==null)throw new IOException("无法读取起始图。");
        host=new FileSystemHost(this);
        host.SectorSize=512;host.SectorsPerAllocationUnit=8;host.MaxComponentLength=255;
        host.FileSystemName="LPAlbum";host.CasePreservedNames=true;host.UnicodeOnDisk=true;
        host.PersistentAcls=true;host.VolumeCreationTime=now;host.VolumeSerialNumber=(uint)(now&0xffffffffUL);
        host.FileInfoTimeout=10000;
        int status=host.Mount(mount,null,true,0);
        if(status<0)throw new IOException("挂载失败 0x"+status.ToString("X8"));
        for(int i=0;i<100&&!Directory.Exists(mount);i++)Thread.Sleep(40);
        if(!Online||Directory.GetFiles(mount).Length!=items.Count)throw new IOException("挂载后的文件数量不符。");
        VerifyStart(album.Selected,selected);
        Motion.Log("按需目录就绪 "+items.Count+" 项。");
    }
    static void VerifyStart(string path,string source){
        var expected=source==null?Motion.CheckSample():Motion.ReadPreview(source);
        using(var stream=File.OpenRead(path))
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            if(stream.Length!=expected.Length||BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=expected.Hash)
                throw new IOException("起始图与原始预览不一致。");
            if(expected.Movie.Length>0){
                stream.Seek(expected.Still.Length-1,SeekOrigin.Begin);
                if(stream.ReadByte()!=expected.Still[expected.Still.Length-1]||stream.ReadByte()!=expected.Movie[0])
                    throw new IOException("视频边界检查失败。");
            }
        }
    }
    FInfo Describe(Snapshot n){
        var f=new FInfo();
        f.FileAttributes=n==root?0x10U:0x01U;
        f.CreationTime=f.LastWriteTime=f.LastAccessTime=f.ChangeTime=now;
        f.IndexNumber=(ulong)n.Index+1;
        f.FileSize=(ulong)n.Size;f.AllocationSize=(f.FileSize+4095UL)&~4095UL;
        return f;
    }
    public override int GetVolumeInfo(out VInfo info){
        info=new VInfo();info.TotalSize=total+1048576UL;info.FreeSize=1048576UL;
        return 0;
    }
    public override int GetSecurityByName(string path,out uint attributes,ref byte[] descriptor){
        Snapshot n;attributes=0;
        if(!lookup.TryGetValue(path,out n))return Missing;
        attributes=Describe(n).FileAttributes;
        if(descriptor!=null)descriptor=acl;
        return 0;
    }
    public override int GetSecurity(object node,object desc,ref byte[] descriptor){
        descriptor=acl;return 0;
    }
    public override int Open(string path,uint options,uint access,out object node,out object desc,out FInfo info,out string normalized){
        node=desc=null;normalized=null;info=new FInfo();
        Snapshot n;
        if(!lookup.TryGetValue(path,out n))return Missing;
        if((access&0x000d0116U)!=0||(options&0x1000)!=0)return Denied;
        node=n;info=Describe(n);normalized=@"\"+n.Name;
        return 0;
    }
    public override int GetFileInfo(object node,object desc,out FInfo info){
        info=Describe((Snapshot)node);return 0;
    }
    public override bool ReadDirectoryEntry(object node,object desc,string pattern,string marker,ref object context,out string name,out FInfo info){
        name=null;info=new FInfo();if(node!=root)return false;
        int index=0;
        if(context!=null)index=(int)context;
        else if(!String.IsNullOrEmpty(marker)){
            Snapshot after;
            if(lookup.TryGetValue(@"\"+marker,out after))index=after.Index;
            else{
                int lo=0,hi=items.Count;
                while(lo<hi){
                    int mid=lo+(hi-lo)/2;
                    if(StringComparer.OrdinalIgnoreCase.Compare(items[mid].Name,marker)<=0)lo=mid+1;else hi=mid;
                }
                index=lo;
            }
        }
        if(index>=items.Count)return false;
        name=items[index].Name;info=Describe(items[index]);context=index+1;return true;
    }
    public override int Read(object node,object desc,IntPtr buffer,ulong offset,uint length,out uint bytes){
        bytes=0;
        if(node==root)return Denied;
        if(offset>=(ulong)((Snapshot)node).Size)return Eof;
        try{bytes=(uint)cache.Copy((Snapshot)node,offset,length,buffer);return 0;}
        catch(Exception){Interlocked.Increment(ref cache.Errors);return BadRead;}
    }
    public void Dispose(){
        if(host!=null){host.Dispose();host=null;}
        cache.Clear();
    }
}
}
#endif
