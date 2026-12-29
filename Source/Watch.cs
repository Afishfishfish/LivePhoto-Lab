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
        this.session=session;this.key=key;this.path=path;
        icon.Text="实况照片 2.0 · "+key;
        try{icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Information;}catch{icon.Icon=SystemIcons.Information;}
        menu.Items.Add(album==null?"原视频模式":"连续浏览 · "+album.Paths.Count+" 张").Enabled=false;
        if(album!=null)album.Populate(menu);
        menu.Items.Add("检查预览文件",null,delegate{Inspect();});
        menu.Items.Add("释放本次预览的内存",null,delegate{StopManually();});
        icon.ContextMenuStrip=menu;
        icon.DoubleClick+=delegate{Inspect();};icon.Visible=true;
        timer.Tick+=delegate{Tick();};timer.Start();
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
            try{
                uint pid;GetWindowThreadProcessId(w,out pid);
                if(pid==0)return true;
                using(var proc=Process.GetProcessById((int)pid)){
                    string name=proc.ProcessName;
                    if(name.IndexOf("Photos",StringComparison.OrdinalIgnoreCase)<0&&
                        name.IndexOf("PhotoViewer",StringComparison.OrdinalIgnoreCase)<0&&
                        name!="ApplicationFrameHost")return true;
                }
                if(HasKey(w)){owner=pid;target=w;match=true;return false;}
            }catch(Exception){}
            return true;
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
        if(!session.Alive){Finish("内存卷进程意外退出");return;}
        long now=age.ElapsedMilliseconds;
        bool match=Locate();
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
                notified=true;icon.ShowBalloonTip(6000,"未匹配到窗口","请在托盘手动释放。始终未识别时将在 10 分钟后退出。",ToolTipIcon.Info);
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
