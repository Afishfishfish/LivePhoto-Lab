using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
namespace LivePhotoLab {
internal static partial class Install {
    const string Title="LivePhoto Lab 2.1";
    const string Name=Title;
    const string PriorName="LivePhoto Lab 2.0";
    const string Id="LivePhotoLab.Photos.20";
    const string FileName="LivePhotoLab2.exe";
    const string Classes=@"Software\Classes\";
    const string Prog=Classes+Id;
    const string App=Classes+@"Applications\"+FileName;
    const string Menu=Classes+@"SystemFileAssociations\.livp\shell\LivePhotoLab.Photos20";
    const string Browse=Menu+".Browse",ExtractMenu=Menu+".Extract";
    const string OpenWith=Classes+@".livp\OpenWithProgids";
    const string State=@"Software\LivePhotoLab\Photos20";
    const string Cap=State+@"\Capabilities";
    const string RegApps=@"Software\RegisteredApplications";
    const string Uninst=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LivePhotoLab.Photos20";
    const string Thumb=@"\ShellEx\{E357FCCD-A995-4576-B01F-234630154E96}";
    static readonly string Parent=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LivePhotoLab");
    static readonly string Dir=Path.Combine(Parent,"Photos20");
    static readonly string Exe=Path.Combine(Dir,FileName);
    static readonly string RemoveFile=Path.Combine(Dir,"Remove.cmd");
    static readonly string Command=Quote(Exe)+" \"%1\"";
    const string OldMenuTitle="用微软照片播放实况 · 2.0";
    const string SingleTitle="仅播放这一张 · 2.1";
    static readonly string SingleCommand=Quote(Exe)+" --single \"%1\"";
    static readonly string IconPath=Quote(Exe)+",0";
    static readonly string SystemCmd=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"cmd.exe");
    static readonly string UninstCmd=Quote(SystemCmd)+" /d /s /c "+Quote(Quote(RemoveFile));
    const string Cleaner="@echo off\r\nsetlocal DisableDelayedExpansion\r\n\"%~dp0LivePhotoLab2.exe\" --remove\r\nif not \"%errorlevel%\"==\"23\" exit /b 1\r\nset \"target=%~dp0\"\r\ncd /d \"%SystemRoot%\"\r\ndel /q \"%~dp0LivePhotoLab2.exe\"\r\nif exist \"%~dp0LivePhotoLab2.exe\" exit /b 1\r\n(del /q \"%~f0\" & rd \"%target:~0,-1%\" 2>nul)\r\n";
    [DllImport("shell32.dll")]static extern void SHChangeNotify(int evt,uint flags,IntPtr a,IntPtr b);
    static void Notify(){SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);}
    static string Quote(string text){return "\""+text+"\"";}
    static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    static string Hash(string file){
        using(var h=SHA256.Create())using(var f=File.OpenRead(file))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
    }
    static object Get(string key,string name){
        using(var k=Registry.CurrentUser.OpenSubKey(key))
            return k==null?null:k.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
    }
    static void Safe(string path){
        if((Directory.Exists(path)||File.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("安装位置包含链接，已停止。");
    }
    static void Paths(){Safe(Parent);Safe(Dir);Safe(Exe);Safe(RemoveFile);}
    static bool Owned(){return Object.Equals(Get(State,"Owner"),Exe);}
    static bool Current(){
        return Same(PhotoShell.Handler(".livp",20),Id)||Same(PhotoShell.Handler(".livp",2),Exe);
    }
    static bool Thumbnail(){
        foreach(string path in new[]{".livp",@"SystemFileAssociations\.livp","LivePhotoLab.LIVP.01",Id}){
            using(var k=Registry.ClassesRoot.OpenSubKey(path+Thumb))
                if(k!=null&&k.GetValue("")!=null)return true;
        }
        return false;
    }
    sealed class Field {
        internal string Path,Key;
        internal object Data;
        internal Field(string p,string k,object v){Path=p;Key=k;Data=v;}
        internal void Add(){
            using(var k=Registry.CurrentUser.CreateSubKey(Path)){
                if(k.GetValue(Key)!=null)throw new IOException("发现同名注册值，未覆盖。");
                k.SetValue(Key,Data,Data is int?RegistryValueKind.DWord:RegistryValueKind.String);
            }
        }
        internal void Undo(){
            using(var k=Registry.CurrentUser.OpenSubKey(Path,true)){
                if(k==null||!Object.Equals(k.GetValue(Key,null,RegistryValueOptions.DoNotExpandEnvironmentNames),Data))return;
                k.DeleteValue(Key,false);
            }
        }
    }
    static List<Field> Fields(string hash){
        return new List<Field>{
            new Field(State,"Owner",Exe),new Field(State,"Hash",hash),
            new Field(Prog,"","LIVP 实况照片"),new Field(Prog+@"\DefaultIcon","",IconPath),
            new Field(Prog+@"\Application","ApplicationName",Name),
            new Field(Prog+@"\Application","ApplicationIcon",IconPath),
            new Field(Prog+@"\shell\open\command","",Command),
            new Field(App,"FriendlyAppName",Name),new Field(App+@"\SupportedTypes",".livp",""),
            new Field(App+@"\shell\open\command","",Command),
            new Field(Menu,"",SingleTitle),new Field(Menu,"Icon",IconPath),
            new Field(Menu+@"\command","",SingleCommand),
            new Field(Browse,"","兼容浏览 · 2.1"),new Field(Browse,"Icon",IconPath),
            new Field(Browse,"MultiSelectModel","Single"),
            new Field(Browse+@"\command","",Quote(Exe)+" --browse \"%1\""),
            new Field(ExtractMenu,"","提取原图和视频…"),new Field(ExtractMenu,"Icon",IconPath),
            new Field(ExtractMenu,"MultiSelectModel","Single"),
            new Field(ExtractMenu+@"\command","",Quote(Exe)+" --extract \"%1\""),
            new Field(Cap,"ApplicationName",Name),new Field(Cap,"ApplicationIcon",IconPath),
            new Field(Cap,"ApplicationDescription","在内存中生成动态预览，用微软照片播放 LIVP。"),
            new Field(Cap+@"\FileAssociations",".livp",Id),
            new Field(RegApps,Name,Cap),new Field(OpenWith,Id,""),
            new Field(Uninst,"DisplayName",Title+" · 实况照片"),
            new Field(Uninst,"DisplayVersion","2.1.0"),new Field(Uninst,"DisplayIcon",IconPath),
            new Field(Uninst,"InstallLocation",Dir),new Field(Uninst,"UninstallString",UninstCmd),
            new Field(Uninst,"NoModify",1),new Field(Uninst,"NoRepair",1)
        };
    }
    static void Prune(string path){
        using(var k=Registry.CurrentUser.OpenSubKey(path)){
            if(k==null||k.ValueCount!=0||k.SubKeyCount!=0)return;
        }
        Registry.CurrentUser.DeleteSubKey(path,false);
    }
    static void Drop(List<Field> values){
        for(int i=values.Count-1;i>=0;--i)values[i].Undo();
        foreach(string root in new[]{Prog,App,Menu,Browse,ExtractMenu,State,Uninst}){
            foreach(string leaf in new[]{@"\shell\open\command",@"\shell\open",@"\shell",@"\command",@"\DefaultIcon",@"\Application",@"\SupportedTypes",@"\Capabilities\FileAssociations",@"\Capabilities",""})
                Prune(root+leaf);
        }
        Notify();
    }
    static void CheckInstalled(){
        Paths();
        if(!Owned()||!File.Exists(Exe)||!Object.Equals(Get(State,"Hash"),Hash(Exe)))
            throw new IOException("未找到完整的 2.x 安装记录，或程序文件已改变。请检查安装目录。");
        if(!File.Exists(RemoveFile)||File.ReadAllText(RemoveFile,Encoding.ASCII)!=Cleaner)
            throw new IOException("卸载入口已改变或丢失，请检查安装目录。");
    }
    static void VerifyInstalledProgram(){
        using(var job=Process.Start(new ProcessStartInfo{
            FileName=Exe,Arguments="--verify-installed",UseShellExecute=false,WorkingDirectory=Dir
        })){
            if(job==null)throw new IOException("无法启动安装后的检查。");
            job.WaitForExit();
            if(job.ExitCode!=0)throw new IOException("安装目录中的程序未通过按需挂载检查，正在撤销更改。");
        }
    }
    static void Update(string previous,string next){
        string staged=Path.Combine(Dir,Guid.NewGuid().ToString("N")+".new"),backup=staged+".bak";
        var installed=FileVersionInfo.GetVersionInfo(Exe);
        var ver=new Version(installed.FileMajorPart,installed.FileMinorPart,installed.FileBuildPart,installed.FilePrivatePart);
        if(ver.CompareTo(typeof(Install).Assembly.GetName().Version)>0)
            throw new IOException("已有较新版本，已取消降级。");
        File.Copy(Application.ExecutablePath,staged,false);
        try{
            if(Hash(staged)!=next||Hash(Exe)!=previous)throw new IOException("安装文件已改变。");
            try{File.Replace(staged,Exe,backup);}
            catch(IOException e){
                if((e.HResult&65535)==32||(e.HResult&65535)==33)
                    throw new IOException("旧版文件仍被占用。请关闭所有预览，等待约 15 秒后再试。",e);
                throw;
            }
            try{
                using(var k=Registry.CurrentUser.OpenSubKey(State,true))k.SetValue("Hash",next);
                CheckInstalled();
                VerifyInstalledProgram();
            }catch{
                File.Replace(backup,Exe,null);
                using(var k=Registry.CurrentUser.OpenSubKey(State,true))k.SetValue("Hash",previous);
                throw;
            }
            try{File.Delete(backup);}catch(IOException){MessageBox.Show("更新已完成。请在关闭旧预览后清理备份文件。\n"+backup,Title);}
            catch(UnauthorizedAccessException){MessageBox.Show("已更新，旧文件备份仍在安装目录。",Title);}
        }finally{if(File.Exists(staged))File.Delete(staged);}
    }
    // Beta used the default command for this menu. Only migrate that exact pair.
    static bool BetaMenu(){
        return Object.Equals(Get(Menu,""),OldMenuTitle)&&
            Object.Equals(Get(Menu+@"\command",""),Command);
    }
    static void ReplaceValue(string key,string before,string after){
        using(var k=Registry.CurrentUser.OpenSubKey(key,true)){
            if(k==null||k.GetValueKind("")!=RegistryValueKind.String||
                !Object.Equals(k.GetValue("",null,RegistryValueOptions.DoNotExpandEnvironmentNames),before))
                throw new IOException("右键菜单已变化，请重新检查。");
            k.SetValue("",after,RegistryValueKind.String);
        }
    }
    static void ChangeMenu(bool upgrade){
        string oldTitle=upgrade?OldMenuTitle:SingleTitle,newTitle=upgrade?SingleTitle:OldMenuTitle;
        ReplaceValue(Menu,oldTitle,newTitle);
        try{ReplaceValue(Menu+@"\command",upgrade?Command:SingleCommand,upgrade?SingleCommand:Command);}
        catch{ReplaceValue(Menu,newTitle,oldTitle);throw;}
    }
    // Only these exact presentation values may migrate. The ProgID, open
    // command, installation path and Windows UserChoice are never reassigned.
    // RC1 already uses the final names and commands. Only its version may change.
    internal static bool IsRc1(int major,int minor,int build,int revision){
        return major==2&&minor==1&&build==0&&revision==10;
    }
    internal static string RcField(string path,string key){
        return path==Uninst&&key=="DisplayVersion"?"2.1.0-rc.1":null;
    }
    static string PriorValue(Field f,bool rc1){
        if(rc1)return RcField(f.Path,f.Key);
        if(f.Path==Menu&&f.Key=="")return "仅播放这一张 · 2.0";
        if(f.Path==Browse&&f.Key=="")return "连续浏览同目录实况 · 2.0";
        if(f.Path==Uninst&&f.Key=="DisplayName")return PriorName+" · 实况照片";
        if(f.Path==Uninst&&f.Key=="DisplayVersion")return "2.0.0";
        if((f.Path==Prog+@"\Application"||f.Path==Cap)&&f.Key=="ApplicationName")return PriorName;
        if(f.Path==App&&f.Key=="FriendlyAppName")return PriorName;
        return null;
    }
    static void Swap(Field field,bool forward,bool rc1){
        string old=PriorValue(field,rc1),desired=(string)field.Data;
        using(var key=Registry.CurrentUser.OpenSubKey(field.Path,true)){
            if(key==null||key.GetValueKind(field.Key)!=RegistryValueKind.String||
                !Object.Equals(key.GetValue(field.Key,null,RegistryValueOptions.DoNotExpandEnvironmentNames),forward?old:desired))
                throw new IOException("升级期间注册信息发生变化。");
            key.SetValue(field.Key,forward?desired:old,RegistryValueKind.String);
        }
    }
    static void VerifyFields(List<Field> list){
        foreach(var f in list)if(!Object.Equals(Get(f.Path,f.Key),f.Data))
            throw new IOException("注册信息检查失败，请重新打开安装包。");
    }
    // Check only this user's installed executable. Never terminate another session.
    static void RequireIdle(){
        int self;
        using(var own=Process.GetCurrentProcess())self=own.Id;
        var running=Process.GetProcessesByName("LivePhotoLab2");
        try{
            foreach(var proc in running){
                if(proc.Id==self)continue;
                try{
                    if(proc.HasExited||!Same(proc.MainModule.FileName,Exe))continue;
                }catch(InvalidOperationException){continue;}
                catch(System.ComponentModel.Win32Exception e){
                    // A process in a different Windows session can be inaccessible.
                    if(e.NativeErrorCode==5||e.NativeErrorCode==299)continue;
                    throw;
                }
                throw new IOException("仍有本版预览正在运行。请关闭对应的照片，等待约 15 秒，或在托盘释放本次预览后再试。");
            }
        }finally{foreach(var proc in running)proc.Dispose();}
    }
    static void Apply(){
        Paths();
        if(Owned()){
            CheckInstalled();
            RequireIdle();
            string previous=Hash(Exe),next=Hash(Application.ExecutablePath);
            var records=Fields(previous);
            var installed=FileVersionInfo.GetVersionInfo(Exe);
            bool legacy=installed.FileMajorPart==2&&installed.FileMinorPart==0;
            bool rc1=IsRc1(installed.FileMajorPart,installed.FileMinorPart,installed.FileBuildPart,installed.FilePrivatePart);
            bool migrate=legacy&&BetaMenu();
            var oldApp=new Field(RegApps,PriorName,Cap);
            bool unregister=legacy&&Object.Equals(Get(RegApps,PriorName),Cap);
            var missing=new List<Field>();
            var edits=new List<Field>();
            foreach(var existing in records){
                if(migrate&&existing.Key==""&&(existing.Path==Menu||existing.Path==Menu+@"\command"))continue;
                object data=Get(existing.Path,existing.Key);
                if(data==null)missing.Add(existing);
                else if(!Object.Equals(data,existing.Data)){
                    if((legacy||rc1)&&Object.Equals(data,PriorValue(existing,rc1)))edits.Add(existing);
                    else throw new IOException("本版注册项已被其他程序修改，未覆盖。");
                }
            }
            var repaired=new List<Field>();
            var swapped=new List<Field>();
            bool changed=false,removed=false;
            try{
                foreach(var v in missing){v.Add();repaired.Add(v);}
                foreach(var v in edits){Swap(v,true,rc1);swapped.Add(v);}
                if(migrate){ChangeMenu(true);changed=true;}
                if(unregister){oldApp.Undo();removed=Get(RegApps,PriorName)==null;}
                VerifyFields(records);
                if(previous!=next)Update(previous,next);
                else VerifyInstalledProgram();
            }catch{
                if(removed)oldApp.Add();
                if(changed)ChangeMenu(false);
                for(int i=swapped.Count-1;i>=0;--i)Swap(swapped[i],false,rc1);
                for(int i=repaired.Count-1;i>=0;--i)repaired[i].Undo();
                throw;
            }
            Notify();
            return;
        }
        if(Directory.Exists(Dir)||File.Exists(Dir))throw new IOException("已存在同名安装目录，未覆盖。");
        foreach(string key in new[]{Prog,App,Menu,Browse,ExtractMenu,State,Uninst})
            using(var k=Registry.CurrentUser.OpenSubKey(key))
                if(k!=null)throw new IOException("已存在同名注册项，未覆盖。");
        var fields=Fields(Hash(Application.ExecutablePath));
        foreach(var v in fields)if(Get(v.Path,v.Key)!=null)throw new IOException("发现已有注册值，未覆盖。");
        Directory.CreateDirectory(Dir);
        var added=new List<Field>();
        bool copied=false,created=false;
        try{
            Paths();
            File.Copy(Application.ExecutablePath,Exe,false);copied=true;
            using(var f=new FileStream(RemoveFile,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;byte[] b=Encoding.ASCII.GetBytes(Cleaner);f.Write(b,0,b.Length);
            }
            foreach(var field in fields){field.Add();added.Add(field);}
            CheckInstalled();
            VerifyInstalledProgram();
            foreach(var field in fields)if(!Object.Equals(Get(field.Path,field.Key),field.Data))
                throw new IOException("注册项回读不一致，已停止。");
            Notify();
        }catch{
            Drop(added);
            if(created)File.Delete(RemoveFile);
            if(copied)File.Delete(Exe);
            if(Directory.Exists(Dir)&&Directory.GetFileSystemEntries(Dir).Length==0)Directory.Delete(Dir);
            throw;
        }
    }
    static int Remove(){
        if(!Owned()){MessageBox.Show("未检测到当前用户的 2.1 安装。",Title);return 1;}
        CheckInstalled();
        var actual=FileVersionInfo.GetVersionInfo(Exe);
        if(actual.FileMajorPart!=2||actual.FileMinorPart!=1)
            throw new IOException("检测到其他版本。请从 Windows 已安装的应用卸载该版本。");
        bool fromApp=Same(Application.ExecutablePath,Exe);
        string q="卸载当前用户的 LivePhoto Lab 2.1？\n\n保留原始照片、独立安装的 1.6 和 WinFsp。升级前的 2.0 不会自动恢复。";
        if(Current())q+="\n\n当前 .livp 默认应用是本版。卸载后可能需要重新选择打开方式。";
        if(MessageBox.Show(q,Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 1;
        RequireIdle();
        if(ThumbnailSetup.Owned()){
            var choice=MessageBox.Show("是否同时移除 v2 安装的整机缩略图组件？这会影响其他用户。\n选「否」可保留，以后可用安装器单独移除。",Title,
                MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
            if(choice==DialogResult.Cancel)return 1;
            if(choice==DialogResult.Yes)ManageThumbnail(false);
        }
        string hash=Hash(Exe);
        if(BetaMenu()){
            new Field(Menu,"",OldMenuTitle).Undo();
            new Field(Menu+@"\command","",Command).Undo();
        }
        var removal=Fields(hash);
        if(IsRc1(actual.FileMajorPart,actual.FileMinorPart,actual.FileBuildPart,actual.FilePrivatePart)){
            foreach(var field in removal){
                string prior=RcField(field.Path,field.Key);
                if(prior!=null)field.Data=prior;
            }
        }
        Drop(removal);
        try{ReleaseCheck.Enabled=false;}catch{}
        if(!fromApp){
            File.Delete(Exe);File.Delete(RemoveFile);
            if(Directory.GetFileSystemEntries(Dir).Length==0)Directory.Delete(Dir);
        }
        MessageBox.Show("已移除本版的打开方式和菜单。若下次双击出现选择框，请选择要使用的程序。",Title);
        return fromApp?23:0;
    }
    static void Settings(){
        using(var child=Process.Start(new ProcessStartInfo{
            FileName="ms-settings:defaultapps?registeredAppUser="+Uri.EscapeDataString(Name),UseShellExecute=true})){}
    }
    static void Guide(){
        if(Current()){
            MessageBox.Show("默认关联已生效。双击本地 .livp 可连续浏览。右键「仅播放这一张」只打开当前文件。",Title);
            return;
        }
        if(MessageBox.Show("安装完成。要打开 Windows 默认应用设置吗？\n\n在 .livp 一栏选择 LivePhoto Lab 2.1，然后点「设置默认值」。\n混合浏览需用微软「照片」作为 JPG 默认应用。若没有跳转，右键任意 .livp → 打开方式 → 选择其他应用 → LivePhoto Lab 2.1 → 始终。",
            Title,MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes){
            try{Settings();}catch{MessageBox.Show("请在 Windows 设置 → 应用 → 默认应用中搜索 .livp，选择 LivePhoto Lab 2.1。",Title);}
        }
    }
    static int Check(){
        bool ok=true;
        var report=new StringBuilder();
        report.AppendLine(Title+"  /  安装器 "+typeof(Install).Assembly.GetName().Version+"  /  x64="+Environment.Is64BitProcess);
        try{CheckInstalled();report.AppendLine("安装文件和记录    正常    "+FileVersionInfo.GetVersionInfo(Exe).FileVersion);}
        catch(Exception ex){ok=false;report.AppendLine("安装检查    "+ex.Message);}
        report.AppendLine("打开命令    "+(Object.Equals(Get(Prog+@"\shell\open\command",""),Command)?"正常":"未匹配"));
        report.AppendLine("微软照片 JPG 入口    "+(PhotoShell.Available()?"可用":"未识别"));
        report.AppendLine("已有缩略图注册    "+(Thumbnail()?"已检测到":"未检测到"));
        report.AppendLine("LIVP 默认应用    "+(Current()?"LivePhoto Lab 2.x":"未选择本版或暂未刷新"));
        try{Motion.Preflight();report.AppendLine("按需卷、兼容内存盘和样片校验    通过");}
        catch(Exception ex){ok=false;report.AppendLine("样片预检失败    "+ex.Message);}
        string text=report.ToString();
        try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Check21.txt"),text,Encoding.UTF8);}catch{}
        if(Owned()&&!Current()&&Object.Equals(Get(RegApps,Name),Cap)){
            if(MessageBox.Show(text+"\n打开默认应用设置？",Title,MessageBoxButtons.YesNo)==DialogResult.Yes)Settings();
        }else MessageBox.Show(text,Title);
        return ok?0:1;
    }
    internal static int Run(string option){
        try{
            using(var gate=new System.Threading.Mutex(false,@"Local\LivePhotoLabSetup20")){
                try{if(!gate.WaitOne(0))throw new IOException("已有安装或检查窗口，请先关闭。");}
                catch(System.Threading.AbandonedMutexException){}
                try{
                    if(option=="--remove")return Remove();
                    if(option=="--check")return Check();
                    using(var ui=new Dashboard()){
                        var result=ui.ShowDialog();
                        if(result==DialogResult.Retry)return 24;
                        if(result==DialogResult.Ignore)return 25;
                        if(result==DialogResult.Yes)return 26;
                    }
                    return 0;
                }finally{gate.ReleaseMutex();}
            }
        }catch(Exception ex){
            string note=Title+"  "+option+"  "+ex.GetType().Name+"  0x"+ex.HResult.ToString("X8")+"\n"+ex.Message;
            try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Error21.txt"),note,Encoding.UTF8);}catch{}
            MessageBox.Show(note,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;
        }
    }
}
}
