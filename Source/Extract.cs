using System;
using System.IO;
using System.Windows.Forms;

namespace LivePhotoLab {
internal static class Extract {
    // Neither ZIP paths nor internal file names are used as output paths.
    static void Write(string path,byte[] data){
        string temp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
        bool created=false;
        try{
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;
                file.Write(data,0,data.Length);file.Flush(true);
            }
            File.Move(temp,path);
            created=false;
        }finally{if(created)File.Delete(temp);}
    }
    internal static string Save(Photo p,string source,string folder,bool still,bool movie){
        if(!still&&!movie)throw new ArgumentException("请至少选择一种原件。");
        if((still&&p.Still==null)||(movie&&p.Movie==null))throw new InvalidDataException("未找到所选原件。");
        string stem=Path.GetFileNameWithoutExtension(source);
        if(String.IsNullOrWhiteSpace(stem))stem="LivePhoto";
        for(int i=0;i<10000;i++){
            string prefix=Path.Combine(folder,stem+(i==0?"":" ("+i+")"));
            string a=prefix+p.ImageExt,b=prefix+p.VideoExt;
            if((still&&(File.Exists(a)||Directory.Exists(a)))||(movie&&(File.Exists(b)||Directory.Exists(b))))continue;
            if(still)Write(a,p.Still);
            if(movie)Write(b,p.Movie);
            return (still?a:"")+(still&&movie?"\n":"")+(movie?b:"");
        }
        throw new IOException("同名文件过多，请换一个空文件夹。");
    }
    internal static void Run(string source){
        var p=Photo.Load(source);
        using(var form=new Form{Text="提取原件  ·  LivePhoto Lab",Width=460,Height=252,
            StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.Font}){
            var still=new CheckBox{Text="原图    "+p.ImageExt,Checked=p.Still!=null,Enabled=p.Still!=null};
            var movie=new CheckBox{Text="原视频    "+p.VideoExt,Checked=p.Movie!=null,Enabled=p.Movie!=null};
            var save=new Button{Text="选择保存目录…",DialogResult=DialogResult.OK};
            var cancel=new Button{Text="取消",DialogResult=DialogResult.Cancel};
            var title=new Label{Text=Path.GetFileName(source),AutoEllipsis=true,UseMnemonic=false};
            title.SetBounds(22,20,396,25);still.SetBounds(22,52,198,30);movie.SetBounds(220,52,198,30);
            var note=new Label{Text="逐字节提取，不转码。同名文件会自动编号。"};
            note.SetBounds(22,98,395,34);save.SetBounds(168,150,148,38);cancel.SetBounds(327,150,90,38);
            form.Controls.AddRange(new Control[]{title,still,movie,note,save,cancel});
            form.AcceptButton=save;form.CancelButton=cancel;
            EventHandler changed=delegate{save.Enabled=still.Checked||movie.Checked;};
            still.CheckedChanged+=changed;movie.CheckedChanged+=changed;
            if(form.ShowDialog()!=DialogResult.OK)return;
            using(var d=new FolderBrowserDialog{Description="选择原件保存位置",SelectedPath=Path.GetDirectoryName(source)}){
                if(d.ShowDialog()!=DialogResult.OK)return;
                try{MessageBox.Show(Save(p,source,d.SelectedPath,still.Checked,movie.Checked),"提取完成");}
                catch(IOException ex){throw new IOException("写入中断，已成功保存的原件将保留，请检查目标目录。\n"+ex.Message,ex);}
            }
        }
    }
}
}
