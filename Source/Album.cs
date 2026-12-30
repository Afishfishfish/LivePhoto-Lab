using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LivePhotoLab {
// Every page is a separate, short-lived directory.
internal sealed class Album {
#if TRIAL21
    internal const int PageSize=128, Budget=128*Photo.MB; // MEMFS fallback only
    internal readonly Dictionary<string,int> Positions=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
#else
    internal const int PageSize=12, Budget=128*Photo.MB;
#endif
    internal readonly string Key="["+Guid.NewGuid().ToString("N").Substring(0,8)+"]";
    internal readonly List<string> Paths=new List<string>();
    internal string Previous, Next, Selected;
    internal ExplorerAlbum Presenter;
    internal int Skipped;
    internal bool Quiet;

    internal const string Filter="照片和实况|*.livp;*.jpg;*.jpeg;*.jpe;*.heic;*.heif;*.png;*.webp;*.gif;*.bmp;*.tif;*.tiff;*.avif";
    internal static bool IsLivp(string file){
        return String.Equals(Path.GetExtension(file),".livp",StringComparison.OrdinalIgnoreCase);
    }
    internal static bool IsStill(string file){
        switch(Path.GetExtension(file).ToLowerInvariant()){
            case ".jpg": case ".jpeg": case ".jpe": case ".heic": case ".heif":
            case ".png": case ".webp": case ".gif": case ".bmp":
            case ".tif": case ".tiff": case ".avif":return true;
            default:return false;
        }
    }
    [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int StrCmpLogicalW(string left,string right);
    static int CompareNames(string left,string right){
        int order=StrCmpLogicalW(Path.GetFileName(left),Path.GetFileName(right));
        return order!=0?order:StringComparer.Ordinal.Compare(left,right);
    }
    // A shared sequence keeps stills between motion photos even for equal stems.
    internal string PreviewName(string file,int index,string mount){
#if TRIAL21
        string prefix="MVIMG_"+(index+1).ToString("D8",System.Globalization.CultureInfo.InvariantCulture)+"_";
#else
        string prefix="MVIMG_"+(index+1).ToString("D2",System.Globalization.CultureInfo.InvariantCulture)+"_";
#endif
        string suffix=" "+Key+(IsLivp(file)?".MP.jpg":Path.GetExtension(file));
        string stem=Path.GetFileNameWithoutExtension(file);
        int room=248-mount.Length-1-prefix.Length-suffix.Length;
        if(room<2)throw new IOException("预览目录路径过长。");
        if(stem.Length>room){
            if(Char.IsHighSurrogate(stem[room-1]))room--;
            stem=stem.Substring(0,room);
        }
        return prefix+stem+suffix;
    }
    internal static List<string> Files(string selected){
        var files=new List<string>{selected};
        foreach(string f in Directory.EnumerateFiles(Path.GetDirectoryName(selected),"*")){
            if((!IsLivp(f)&&!IsStill(f))||
               String.Equals(f,selected,StringComparison.OrdinalIgnoreCase))continue;
            try{
                if((File.GetAttributes(f)&(FileAttributes.Hidden|FileAttributes.System|
                    FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
            }catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            files.Add(f);
        }
        files.Sort(CompareNames);
        return files;
    }

    // Center the clicked photo. A tray page starts immediately outside the last visible range.
    internal static int StartIndex(int pos,int count,int direction){
        if(direction>0)return pos;
        if(direction<0)return Math.Max(0,pos-PageSize+1);
        return Math.Max(0,Math.Min(pos-PageSize/2,count-PageSize));
    }
    internal static int EndIndex(int pos,int count,int direction,int first){
        if(direction<0)return pos+1;
        return Math.Min(count,first+PageSize);
    }
    internal SortedDictionary<int,Motion.Picture> Prepare(List<string> all,int pos,Motion.Picture primary,int direction){
        int first=StartIndex(pos,all.Count,direction);
        int last=EndIndex(pos,all.Count,direction,first);
        var page=new SortedDictionary<int,Motion.Picture>();
        page.Add(pos,primary);
        int used=primary.Length;
        // Keep the clicked item even if it alone exceeds the group budget.
        for(int d=1;d<PageSize;d++){
            foreach(int i in new[]{pos-d,pos+d}){
                if(i<first||i>=last)continue;
                Motion.Picture picture=null;
                if(used<Budget){
                    try{
                        picture=Motion.ReadPreview(all[i],Budget-used);
                    }catch(Exception e){
                        if(e is OutOfMemoryException)throw;
                        Motion.Log("跳过相邻文件 "+e.GetType().Name);Skipped++;continue;
                    }
                }
                if(picture==null||picture.Length>Budget-used){
                    if(i<pos)first=i+1;else last=i;
                    continue;
                }
                page.Add(i,picture);used+=picture.Length;
            }
        }
        if(first>0)Previous=all[first-1];
        if(last<all.Count)Next=all[last];
        return page;
    }
    internal string Publish(RamSession session,string selected,Motion.Picture primary,int direction){
        List<string> all=Files(selected);
        int pos=all.IndexOf(selected);
        var page=Prepare(all,pos,primary,direction);
        int largest=primary.Length;
        foreach(var picture in page.Values)largest=Math.Max(largest,picture.Length);
        session.Mount(largest);
        foreach(var item in page){
            string name=PreviewName(all[item.Key],Paths.Count,session.MountPoint);
            session.Publish(name,item.Value,item.Key==pos);
            string path=Path.Combine(session.MountPoint,name);
            Paths.Add(path);
            if(item.Key==pos)Selected=path;
        }
        return Selected;
    }
    internal int IndexInTitle(string title){
        if(title.IndexOf(Key,StringComparison.OrdinalIgnoreCase)<0)return -1;
#if TRIAL21
        if(Positions.Count>0){
            int start=title.IndexOf("MVIMG_",StringComparison.OrdinalIgnoreCase);
            int end=title.LastIndexOf(Key,StringComparison.OrdinalIgnoreCase);
            int offset;
            if(start>=0&&end>start&&Positions.TryGetValue(title.Substring(start,end+Key.Length-start),out offset))return offset;
            return -1;
        }
#endif
        for(int i=0;i<Paths.Count;i++){
            string name=Path.GetFileName(Paths[i]);
            // Match the sequence and original stem through the session marker.
            // Photos can hide the last extension or both .MP and .jpg.
            string token=name.Substring(0,name.LastIndexOf(Key,StringComparison.OrdinalIgnoreCase)+Key.Length);
            if(title.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0)return i;
        }
        return -1;
    }
    static void StartPage(string file,string action){
        using(var process=Process.Start(new ProcessStartInfo{
            FileName=Application.ExecutablePath,Arguments=action+" \""+file+"\"",UseShellExecute=false})){}
    }
    static void Add(ContextMenuStrip menu,string label,Action action){
        menu.Items.Add(label,null,delegate{
            try{action();}catch(Exception e){MessageBox.Show(e.Message,"连续浏览");}
        });
    }
    internal void Populate(ContextMenuStrip menu){
        if(Previous!=null)Add(menu,"打开上一组",delegate{StartPage(Previous,Quiet?"--quiet-prev":"--browse-prev");});
        if(Next!=null)Add(menu,"打开下一组",delegate{StartPage(Next,Quiet?"--quiet-next":"--browse-next");});
        if(Skipped>0)menu.Items.Add("未能读取 "+Skipped+" 张相邻照片").Enabled=false;
        menu.Items.Add(new ToolStripSeparator());
    }
}
}
