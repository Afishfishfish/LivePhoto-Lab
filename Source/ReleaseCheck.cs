using System;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LivePhotoLab {
internal static class ReleaseCheck {
    const string Project="/Afishfishfish/LivePhoto-Lab/releases/";
    const string Address="https://github.com"+Project+"latest";
    const string Pref=@"Software\LivePhotoLab\Preferences";
    const string Opt="CheckReleasesOnSetup21";
    internal static bool Enabled{
        get{return Object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+Pref,Opt,null),1);}
        set{
            if(value){
                using(var key=Registry.CurrentUser.CreateSubKey(Pref))key.SetValue(Opt,1,RegistryValueKind.DWord);
            }else{
                using(var key=Registry.CurrentUser.OpenSubKey(Pref,true))if(key!=null)key.DeleteValue(Opt,false);
            }
        }
    }
    internal static Version VersionFromLocation(string location){
        Uri uri;
        if(String.IsNullOrEmpty(location)||!Uri.TryCreate(new Uri(Address),location,out uri)||
            uri.Scheme!="https"||uri.Host!="github.com"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)return null;
        string prefix=Project+"tag/v";
        if(!uri.AbsolutePath.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return null;
        Version v;
        return Version.TryParse(uri.AbsolutePath.Substring(prefix.Length),out v)&&v.Build>=0&&v.Revision<0?v:null;
    }
    static void Open(){
        using(var process=Process.Start(new ProcessStartInfo(Address){UseShellExecute=true})){}
    }
    // A single user-initiated request, or an opt-in check on opening setup.
    // No credentials, paths, images or automatic package downloads.
    internal static void Start(Button button,bool interactive){
        if(!button.Enabled)return;
        button.Enabled=false;
        button.Text="正在检查…";
        ThreadPool.QueueUserWorkItem(delegate{
            Version latest=null;
            try{
                var req=(HttpWebRequest)WebRequest.Create(Address);
                req.Method="GET";req.Timeout=7000;req.ReadWriteTimeout=7000;
                req.AllowAutoRedirect=false;req.UserAgent="LivePhoto-Lab-Release-Check";
                using(var resp=(HttpWebResponse)req.GetResponse())
                    latest=VersionFromLocation(resp.Headers["Location"]);
            }catch(Exception){}
            try{
                button.BeginInvoke((MethodInvoker)delegate{
                    if(button.IsDisposed)return;
                    button.Enabled=true;
                    bool newer=latest!=null&&latest.CompareTo(new Version(2,1,0))>=0;
                    button.Text=newer?"查看 v"+latest:"检查更新";
                    if(!interactive)return;
                    string note=latest==null?"未取得 GitHub 最新正式版信息。":
                        "GitHub 最新正式版为 v"+latest+"。"+(newer?"可查看正式版。":"当前安装器为 2.1 RC1。");
                    if(MessageBox.Show(note+"\n要打开项目发布页吗？","LivePhoto Lab",MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
                        try{Open();}catch(Exception){MessageBox.Show(Address);}
                    }
                });
            }catch(InvalidOperationException){}
        });
    }
}
}
