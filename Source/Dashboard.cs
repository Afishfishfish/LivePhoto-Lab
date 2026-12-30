using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace LivePhotoLab {
internal static partial class Install {
    static void ManageThumbnail(bool install){
        if(install&&Thumbnail())throw new IOException("已有缩略图注册，保留现状。");
        using(var job=Process.Start(new ProcessStartInfo{
            FileName=Application.ExecutablePath,UseShellExecute=true,Verb="runas",
            Arguments=install?"--thumb-install":"--thumb-remove"})){
            if(job==null)throw new IOException("未能启动缩略图组件。");
            job.WaitForExit();
            if(job.ExitCode!=0)throw new IOException("缩略图操作未完成。请先关闭使用中的资源管理器窗口。");
        }
        Notify();
    }
    sealed class Dashboard:Form {
        readonly Color ink=Color.FromArgb(24,40,52), teal=Color.FromArgb(0,114,105);
        readonly Label status,engine,photos,thumb,action;
        readonly Button install,manage,defaults,remove,trial;
        Label Line(int x,int y,int w,int h,string text,Color color,float size,bool bold){
            var label=new Label{Text=text,ForeColor=color,UseMnemonic=false,
                Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),
                TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
            label.SetBounds(x,y,w,h);Controls.Add(label);return label;
        }
        Button Item(string text,int x,int y,int w,Action handler,bool primary){
            var button=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?teal:Color.White,
                ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
            button.FlatAppearance.BorderColor=primary?teal:Color.FromArgb(203,218,222);
            button.SetBounds(x,y,w,40);
            button.Click+=delegate{
                try{
                    Enabled=false;UseWaitCursor=true;
                    action.Text="正在处理，请稍候…";action.Refresh();
                    handler();
                    action.Text="操作完成";
                }catch(OperationCanceledException){action.Text="已取消";}
                catch(System.ComponentModel.Win32Exception ex){
                    action.Text="操作已中止";if(ex.NativeErrorCode!=1223)MessageBox.Show(ex.Message,Install.Title);
                }catch(Exception ex){
                    action.Text="操作未完成";MessageBox.Show(ex.Message,Install.Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                }finally{Enabled=true;UseWaitCursor=false;Scan();}
            };
            Controls.Add(button);return button;
        }
        internal Dashboard(){
            SuspendLayout();
            AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
            Text="LivePhoto Lab  ·  2.1.0";
            ClientSize=new Size(612,608);
            Font=new Font("Microsoft YaHei UI",9.5f);
            BackColor=Color.FromArgb(245,249,249);
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=false;MinimizeBox=true;
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Line(26,14,438,48,"LivePhoto Lab",ink,22,true);
            Line(440,22,150,32,"v2.1.0   /   x64",teal,11,true);
            Line(28,62,564,30,"双击本地 LIVP，用微软「照片」在同一窗口浏览实况和普通照片。",ink,10,false);
            status=Line(28,104,558,32,"",teal,11,true);
            Line(28,137,558,28,Dir,Color.DimGray,9,false);
            engine=Line(28,183,380,40,"",ink,10,false);
            photos=Line(28,233,380,40,"",ink,10,false);
            thumb=Line(28,283,380,40,"",ink,10,false);
            Item("WinFsp 官网 ↗",422,183,160,delegate{
                using(var p=Process.Start(new ProcessStartInfo("https://winfsp.dev/rel/"){UseShellExecute=true})){}
            },false);
            defaults=Item("默认应用设置",422,233,160,Settings,false);
            manage=Item("安装缩略图",422,283,160,delegate{
                bool add=!ThumbnailSetup.Owned();
                if(MessageBox.Show(add?"为所有用户安装 LIVP 缩略图？需要管理员权限。":"移除 v2 安装的整机缩略图？将影响所有用户。",
                    Install.Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                    ManageThumbnail(add);
                else throw new OperationCanceledException("已取消");
            },false);
            Line(28,328,390,34,"按需浏览整份目录，预览缓存目标 128 MiB。",ink,9.5f,false);
            var updates=new Button{Text="检查更新",FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=ink};
            updates.SetBounds(422,344,160,40);updates.FlatAppearance.BorderColor=Color.FromArgb(203,218,222);
            updates.Click+=delegate{ReleaseCheck.Start(updates,true);};Controls.Add(updates);
            var opt=new CheckBox{Text="打开安装面板时检查 GitHub 正式版",ForeColor=Color.DimGray};
            opt.SetBounds(28,363,380,30);Controls.Add(opt);
            try{opt.Checked=ReleaseCheck.Enabled;}catch{opt.Enabled=false;}
            opt.CheckedChanged+=delegate{
                try{ReleaseCheck.Enabled=opt.Checked;}catch(Exception e){MessageBox.Show(e.Message,Install.Title);}
            };
            Shown+=delegate{if(opt.Checked)ReleaseCheck.Start(updates,false);};
            install=Item("安装 2.1",28,413,218,delegate{
                if(!PhotoShell.Available())throw new IOException("未识别微软照片，请先确认可以用它打开 JPG。");
                if(Owned())RequireIdle();
                if(Owned()&&File.Exists(Exe)&&FileVersionInfo.GetVersionInfo(Exe).FileMinorPart==0){
                    if(MessageBox.Show("将原位升级 2.0，沿用程序目录和 .livp 打开方式。\n安装成功后若要回到 2.0，需卸载 2.1 再安装旧版。\n\n继续升级？",Install.Title,
                        MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                        throw new OperationCanceledException();
                }
                Motion.Preflight();Apply();Guide();
            },true);
            Item("重新检测",258,413,104,delegate{Scan();},false);
            Item("自检",374,413,96,delegate{if(Check()!=0)throw new IOException("自检未通过，请按报告处理后重试。");},false);
            remove=Item("卸载 2.1",482,413,100,delegate{if(Install.Remove()!=0)throw new OperationCanceledException("已取消卸载");},false);
            action=Line(28,466,552,32,"可先试用。更新前请关闭所有预览，等待约 15 秒。",teal,9,false);
            trial=new Button{Text="按需试用",DialogResult=DialogResult.Retry,
                FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=teal};
            trial.SetBounds(28,509,176,40);Controls.Add(trial);
            var compat=new Button{Text="兼容试用",DialogResult=DialogResult.Yes,
                FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=ink};
            compat.SetBounds(217,509,176,40);Controls.Add(compat);
            var locate=new Button{Text="仅定位，由我双击",DialogResult=DialogResult.Ignore,
                FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=ink};
            locate.SetBounds(406,509,176,40);Controls.Add(locate);
            Line(28,554,560,38,"先点「按需试用」打开 Demo 中的 12.livp。兼容试用会显示资源管理器。",ink,9,false);
            Scan();ResumeLayout(true);
        }
        void Scan(){
            bool owned=Owned(),native=ThumbnailSetup.Owned(),other=Thumbnail();
            bool prior=false,rc1=false;
            status.Text=owned?(Current()?"已安装  ·  已设为 LIVP 默认应用":"已安装  ·  尚未设为 LIVP 默认应用"):"尚未安装  ·  当前用户";
            if(owned&&File.Exists(Exe)){
                try{
                    var version=FileVersionInfo.GetVersionInfo(Exe);
                    prior=version.FileMajorPart==2&&version.FileMinorPart==0;
                    rc1=Install.IsRc1(version.FileMajorPart,version.FileMinorPart,version.FileBuildPart,version.FilePrivatePart);
                    bool currentBuild=version.FileMajorPart==2&&version.FileMinorPart==1&&
                        version.FileBuildPart==0&&version.FilePrivatePart==11;
                    status.Text+=rc1?"  ·  2.1 RC1":currentBuild?"  ·  v2.1.0":"  ·  内部版本 "+version.FileVersion;
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.ComponentModel.Win32Exception){}
            }
            install.Text=rc1?"升级到 2.1.0 正式版":prior?"从 2.0 升级到 2.1":owned?"更新或修复 2.1":"安装 2.1";
            remove.Enabled=owned&&!prior;defaults.Enabled=owned&&!prior;
            bool mem=true;
            try{RamSession.Locate();}catch(RamError){mem=false;}
            bool ready=Continuous.Ready;
            install.Enabled=mem&&ready;trial.Enabled=ready;
            engine.Text=!Continuous.Present?"请安装 WinFsp，勾选 Developer":
                !ready?"组件已检测到，请重新打开安装包":!mem?"请为 WinFsp 补装 Developer":"WinFsp     按需组件和 MEMFS 均已检测到";
            if(!install.Enabled)action.Text="安装或修改 WinFsp 后，请关闭并重新运行此安装包。";
            photos.Text="微软照片     "+(PhotoShell.IsDefault()?"JPG 默认打开方式正常":"混合浏览需将 JPG 默认设为「照片」");
            thumb.Text="缩略图         "+(native?"由 v2 管理":other?"已有注册，保持不变":"可选安装");
            manage.Enabled=native||(!other&&owned&&!prior);
            manage.Text=native?"移除缩略图":other?"保留已有组件":"安装缩略图";
        }
    }
}
}
