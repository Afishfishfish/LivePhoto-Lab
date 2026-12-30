using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LivePhotoLab {
internal sealed class PhotoWatch:ApplicationContext {
    delegate bool Visitor(IntPtr hwnd,IntPtr state);
    [DllImport("user32.dll")]static extern bool EnumWindows(Visitor fn,IntPtr state);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int size);
    readonly Album album;
    int visibleIndex=-1;
    readonly ToolStripMenuItem stateInfo=new ToolStripMenuItem("等待照片窗口"){Enabled=false};
    readonly Timer timer=new Timer{Interval=1000};
    readonly NotifyIcon icon=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly Stopwatch age=Stopwatch.StartNew();
    readonly RamSession session;
    readonly string key,path;

    IntPtr target;
    uint owner;
    bool seen,notified,stopping,busy;
    string previous="";
    long lostSince=-1,hiddenSince=-1;
    internal PhotoWatch(RamSession session,string key,string path,Album album){
        this.session=session;this.key=key;this.path=path;this.album=album;
#if TRIAL21
        icon.Text="LivePhoto Lab 2.1 测试 · "+key;
#else
        icon.Text="实况照片 2.0 · "+key;
#endif
        try{icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Information;}catch{icon.Icon=SystemIcons.Information;}
#if TRIAL21
        menu.Items.Add((session.StreamDrive==null?"兼容预载":"按需浏览")+" · "+album.Paths.Count+" 张").Enabled=false;
        if(session.StreamDrive!=null){
            var usage=new ToolStripMenuItem("读取统计"){Enabled=false};
            menu.Items.Add(usage);
            menu.Opening+=delegate{usage.Text=session.StreamDrive.Stats;};
        }
#else
        menu.Items.Add(album==null?"原视频模式":(album.Quiet?"后台相册 · ":"兼容浏览 · ")+album.Paths.Count+" 张").Enabled=false;
#endif
        if(album!=null){
            menu.Items.Add(stateInfo);
            menu.Items.Add("在资源管理器定位本组",null,delegate{
                try{PhotoShell.Open(visibleIndex>=0?album.Paths[visibleIndex]:path,"manual");}
                catch(Exception ex){MessageBox.Show(ex.Message,"连续浏览");}
            });
            album.Populate(menu);
        }
#if TRIAL21
        menu.Items.Add("查看预览信息",null,delegate{Inspect();});
#else
        menu.Items.Add(album==null?"检查预览文件":"检查最初选中的预览",null,delegate{Inspect();});
#endif
        menu.Items.Add("释放本次预览的内存",null,delegate{StopManually();});
        icon.ContextMenuStrip=menu;
        icon.DoubleClick+=delegate{Inspect();};icon.Visible=true;
        if(album!=null&&album.Presenter!=null)timer.Interval=250;
        timer.Tick+=delegate{Tick();};timer.Start();
    }
    static bool IsPhotos(uint pid){
        if(pid==0)return false;
        try{
            using(var proc=Process.GetProcessById((int)pid)){
                string name=proc.ProcessName;
                return name.IndexOf("Photos",StringComparison.OrdinalIgnoreCase)>=0||
                    name.IndexOf("PhotoViewer",StringComparison.OrdinalIgnoreCase)>=0||
                    name=="ApplicationFrameHost";
            }
        }catch(Exception){return false;}
    }
    void Inspect(){
        if(stopping||busy)return;
        busy=true;
        try{
            Motion.Diagnostic=true;
            string status=session.Probe("手动检查 "+previous+"，经过 "+(long)age.Elapsed.TotalSeconds+" 秒",true);
            if(MessageBox.Show(status+"\n\n要在资源管理器中选中同一个内存文件吗？可右键选「打开方式 → 照片」。",
                "实况照片 · 重新打开",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
                PhotoShell.Open(path,"manual");
                target=IntPtr.Zero;seen=false;notified=false;lostSince=hiddenSince=-1;age.Restart();
            }
        }catch(Exception e){MessageBox.Show(e.Message,"内存预览检查");}
        finally{busy=false;}
    }
    void StopManually(){
        if(stopping||busy)return;
        busy=true;
        try{
            if(MessageBox.Show("确认释放本次预览？请先关闭对应的照片窗口。\n"+key,"LivePhoto Lab 2.0",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Finish("手动释放");
        }finally{busy=false;}
    }
    bool Same(){
        if(target==IntPtr.Zero||!IsWindow(target))return false;
        uint pid;return GetWindowThreadProcessId(target,out pid)!=0&&pid!=0&&pid==owner;
    }
    bool HasKey(IntPtr h){
        var title=new StringBuilder(512);
        return GetWindowText(h,title,title.Capacity)>0&&title.ToString().IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0;
    }
    bool Locate(){
        if(Same()&&IsWindowVisible(target)&&HasKey(target))return true;
        bool match=false;
        EnumWindows(delegate(IntPtr w,IntPtr state){
            if(!IsWindowVisible(w))return true;
            if(!HasKey(w))return true;
            uint pid;GetWindowThreadProcessId(w,out pid);
            if(!IsPhotos(pid))return true;
            owner=pid;target=w;match=true;return false;
        },IntPtr.Zero);
        return match;
    }
    void State(string note){
        if(note!=previous){
            previous=note;Motion.Log("窗口状态  "+note);
        }
    }
    void Tick(){
        if(stopping||busy)return;
        if(!session.Alive){
            Finish("内存卷进程意外退出");
            MessageBox.Show("本次内存卷已提前退出。请关闭失效的预览，检查 WinFsp 后重新打开原件。",
                "LivePhoto Lab 2.0",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        long now=age.ElapsedMilliseconds;
        bool match=Locate();
        if(timer.Interval<1000&&(match||now>12000))timer.Interval=1000;
        if(match&&album!=null){
            var title=new StringBuilder(512);
            if(GetWindowText(target,title,title.Capacity)>0){
                int index=album.IndexInTitle(title.ToString());
                if(index>=0&&index!=visibleIndex){
                    if(album.Presenter!=null){
                        var presenter=album.Presenter;album.Presenter=null;
                        presenter.OnPhotoVisible(target);
                    }
                    visibleIndex=index;
                    stateInfo.Text="照片窗口 · 第 "+(index+1)+" / "+album.Paths.Count+" 张";
                }
            }
        }
        if(match||Same()){
            seen=true;lostSince=-1;
            if(match||IsWindowVisible(target)){
                hiddenSince=-1;
                State(match?"已匹配本张照片":"标题改变，窗口和进程仍在，保持挂载");
            }else{
                if(hiddenSince<0)hiddenSince=now;
                State("窗口隐藏，暂时保留内存卷");
                if(now-hiddenSince>=180000){Finish("窗口已连续隐藏 3 分钟");return;}
            }
        }else if(seen){
            if(lostSince<0)lostSince=now;
            hiddenSince=-1;
            State("原窗口句柄已失效，等待替代窗口");
            if(now-lostSince>=12000){Finish("窗口已消失 12 秒，释放内存");return;}
        }else{
            State("等待匹配窗口");
            if(now>=20000&&!notified){
                notified=true;icon.ShowBalloonTip(6000,"未匹配到窗口","若照片未打开，可右键原件选连续浏览。当前预览可在托盘手动释放。",ToolTipIcon.Info);
            }
            if(now>=600000){Finish("未识别窗口，10 分钟到期");return;}
        }
    }
    void Finish(string why){
        if(stopping)return;
        stopping=true;timer.Stop();icon.Visible=false;Motion.Log(why);
        if(Motion.Diagnostic&&session.Alive)session.Probe("卸载前",true);
        ExitThread();
    }
    protected override void Dispose(bool disposing){
        if(disposing){timer.Stop();timer.Dispose();icon.Visible=false;icon.Dispose();menu.Dispose();}
        base.Dispose(disposing);
    }
}
}
