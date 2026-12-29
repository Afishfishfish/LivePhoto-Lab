using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace LivePhotoLab {
// Deterministic state only. -1 means "do nothing". Let Photos handle the press first.
internal sealed class ArrowStep {
    int origin=-1, direction=0;
    long due=0;
    bool armed=false;

    internal void Reset(){
        origin=-1;direction=0;due=0;armed=false;
    }
    internal int Step(long now,int index,int count,bool left,bool right,bool modified){
        if(index<0||index>=count||modified||(left&&right)){
            Reset();return -1;
        }
        if(index!=origin){
            Reset();origin=index;
        }
        if((direction==1&&left)||(direction==-1&&right)){
            Reset();return -1;
        }
        if(!left&&!right)armed=true;
        else if(armed&&direction==0){
            armed=false;direction=left?-1:1;due=now+400;
        }
        if(direction==0||now<due)return -1;
        int next=index+direction;
        direction=0;armed=false;
        return next>=0&&next<count?next:-1;
    }
}

// Every page is a separate, short-lived directory.
internal sealed class Album {
    internal const int PageSize=12, Budget=128*Photo.MB;
    internal readonly string Key="MVIMG_"+Guid.NewGuid().ToString("N").Substring(0,10)+"_";
    internal readonly List<string> Labels=new List<string>(), Paths=new List<string>();
    internal string Previous, Next, Selected;
    internal int Skipped;

    internal static List<string> Files(string selected){
        var files=new List<string>{selected};
        foreach(string f in Directory.EnumerateFiles(Path.GetDirectoryName(selected),"*.livp")){
            if(!String.Equals(Path.GetExtension(f),".livp",StringComparison.OrdinalIgnoreCase)||
               String.Equals(f,selected,StringComparison.OrdinalIgnoreCase))continue;
            try{
                if((File.GetAttributes(f)&(FileAttributes.Hidden|FileAttributes.System|
                    FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
            }catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            files.Add(f);
        }
        files.Sort(StringComparer.OrdinalIgnoreCase);
        return files;
    }

    internal string Publish(RamSession session,string selected,Motion.Picture primary){
        List<string> all=Files(selected);
        int pos=all.IndexOf(selected),first=pos-pos%PageSize,last=Math.Min(first+PageSize,all.Count);
        var page=new SortedDictionary<int,Motion.Picture>();
        page.Add(pos,primary);
        int used=primary.Length,largest=primary.Length;
        // Keep the clicked item even if it alone exceeds the group budget.
        for(int d=1;d<PageSize;d++){
            foreach(int i in new[]{pos-d,pos+d}){
                if(i<first||i>=last)continue;
                Motion.Picture picture=null;
                if(used<Budget){
                    try{
                        var p=Photo.Load(all[i]);
                        if(p.Still==null||p.Movie==null)throw new InvalidDataException();
                        picture=Motion.Original(p);
                    }catch(Exception e){
                        if(e is OutOfMemoryException)throw;
                        Motion.Log("跳过相邻文件 "+e.GetType().Name);Skipped++;continue;
                    }
                }
                if(picture==null||picture.Length>Budget-used){
                    if(i<pos)first=i+1;else last=i;
                    continue;
                }
                page.Add(i,picture);used+=picture.Length;largest=Math.Max(largest,picture.Length);
            }
        }
        if(first>0)Previous=all[first-1];
        if(last<all.Count)Next=all[last];
        session.Mount(largest);
        foreach(var item in page){
            string name=Key+item.Key.ToString("D6")+".MP.jpg";
            session.Publish(name,item.Value,item.Key==pos);
            string path=Path.Combine(session.MountPoint,name);
            Paths.Add(path);Labels.Add(Path.GetFileName(all[item.Key]));
            if(item.Key==pos)Selected=path;
        }
        return Selected;
    }
    internal int IndexInTitle(string title){
        int at=title.IndexOf(Key,StringComparison.OrdinalIgnoreCase);
        if(at<0)return -1;
        for(int i=0;i<Paths.Count;i++){
            string token=Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(Paths[i]));
            if(title.IndexOf(token,StringComparison.OrdinalIgnoreCase)==at)return i;
        }
        return -1;
    }
    static void StartPage(string file){
        using(var process=Process.Start(new ProcessStartInfo{
            FileName=Application.ExecutablePath,Arguments="--browse \""+file+"\"",UseShellExecute=false})){}
    }
    static void Add(ContextMenuStrip menu,string label,Action action){
        menu.Items.Add(label,null,delegate{
            try{action();}catch(Exception e){MessageBox.Show(e.Message,"连续浏览");}
        });
    }
    internal void Populate(ContextMenuStrip menu){
        if(Previous!=null)Add(menu,"打开上一组",delegate{StartPage(Previous);});
        for(int i=0;i<Paths.Count;i++){
            string file=Paths[i];
            Add(menu,(file==Selected?"●  ":"    ")+Labels[i].Replace("&","&&"),
                delegate{PhotoShell.Open(file,PhotoShell.Preferred());});
        }
        if(Next!=null)Add(menu,"打开下一组",delegate{StartPage(Next);});
        if(Skipped>0)menu.Items.Add("未能读取 "+Skipped+" 张相邻照片").Enabled=false;
        menu.Items.Add(new ToolStripSeparator());
    }
}
}
