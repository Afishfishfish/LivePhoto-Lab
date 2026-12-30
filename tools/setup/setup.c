// LivePhoto Lab. Windows x64 offline bootstrap, built without a C runtime.
// All inputs, names and compiler switches in payload.h come from this repo.
typedef unsigned short W;
typedef unsigned int D;
typedef void *H;
typedef struct {D size; H reserved, desktop, title; D dims[7], flags; W show, cb; H extra, in, out, err;} Startup;
typedef struct {H proc,thread; D pid,tid;} Process;
typedef struct {D size;H descriptor; int inherit;} Security;
typedef struct {D fields[11];W name[260],alt[14];} FindData;
_Static_assert(sizeof(Startup)==104 && sizeof(Security)==24 && sizeof(FindData)==592,"Windows x64");
D GetTempPathW(D,W*),GetWindowsDirectoryW(W*,D),GetFileAttributesW(const W*),GetLastError(void);
W *lstrcpyW(W*,const W*),*lstrcatW(W*,const W*),*GetCommandLineW(void),**CommandLineToArgvW(W*,int*);
int lstrcmpW(const W*,const W*);
int CreateDirectoryW(const W*,H),RemoveDirectoryW(const W*),DeleteFileW(const W*);
H FindFirstFileW(const W*,FindData*),CreateFileW(const W*,D,D,Security*,D,D,H);
int FindClose(H),CloseHandle(H),WriteFile(H,const void*,D,D*,H);
int CreateProcessW(const W*,W*,H,H,int,D,H,const W*,Startup*,Process*);
D WaitForSingleObject(H,D);
int GetExitCodeProcess(H,D*),CoCreateGuid(void*),MessageBoxW(H,const W*,const W*,D);
void ExitProcess(D) __attribute__((noreturn));
#define BAD ((H)-1)
#define TITLE L"LivePhoto Lab 2.1.0 RC1   /   x64"
#include "payload.h"

static W dir[512]={1},fw[512]={1},compiler[512]={1},comp[512]={1},file[512]={1},cmd[4096]={1},logpath[512]={1},app[512]={1};
static void path(W *dst,const W *base,const W *tail){
    lstrcpyW(dst,base);lstrcatW(dst,tail);
}
static void add(const W *s){lstrcatW(cmd,s);}
int SHGetFolderPathW(H,int,H,D,W*);
static int winfsp(int folder){
    W root[512];
    if(SHGetFolderPathW(0,folder,0,0,root)!=0)return 0;
    lstrcatW(root,L"\\WinFsp\\bin\\winfsp-msil.dll");
    if(GetFileAttributesW(root)==~0u)return 0;
    add(L"/define:STREAM21 /r:\"");add(root);add(L"\" ");
    return 1;
}
static int prepare(void){
    D n=GetWindowsDirectoryW(fw,260);
    if(!n||n>128)return 0;
    path(comp,fw,L"\\Microsoft.NET\\assembly\\GAC_MSIL\\System.IO.Compression\\");
    lstrcatW(fw,L"\\Microsoft.NET\\Framework64\\v4.0.30319");
    path(compiler,fw,L"\\csc.exe");
    if(GetFileAttributesW(compiler)==~0u)return 0;
    path(file,fw,L"\\System.IO.Compression.dll");
    if(GetFileAttributesW(file)==~0u){
        FindData data;
        path(file,comp,L"v4.0_*");
        H find=FindFirstFileW(file,&data);
        if(find==BAD)return 0;
        FindClose(find);
        path(file,comp,data.name);
        lstrcatW(file,L"\\System.IO.Compression.dll");
        if(GetFileAttributesW(file)==~0u)return 0;
    }
    path(cmd,L"\"",compiler);add(L"\" /noconfig /lib:\"");add(fw);
    add(L"\" /lib:\"");add(fw);add(L"\\WPF\" /r:\"");add(file);add(L"\" ");
    if(!winfsp(0x2a))winfsp(0x26);
    add(options);
    return 1;
}
static int make_temp(void){
    D n=GetTempPathW(260,dir);
    unsigned char id[16];
    if(!n||n>170||CoCreateGuid(id))return 0;
    lstrcatW(dir,L"LivePhotoLab-");n+=13;
    for(int i=0;i<16;i++){
        const W *digits=L"0123456789abcdef";
        dir[n++]=digits[id[i]>>4];dir[n++]=digits[id[i]&15];
    }
    dir[n]=0;
    return CreateDirectoryW(dir,0);
}
static int save(const W *name,const void *data,D length){
    path(file,dir,name);
    H h=CreateFileW(file,0x40000000,0,0,1,128,0);
    if(h==BAD)return 0;
    D count=0;
    int ok=WriteFile(h,data,length,&count,0)&&count==length;
    CloseHandle(h);return ok;
}
static int launch(W *exe,H log,int *started){
    Startup si={0}; Process pi; D code=1;
    si.size=sizeof(si);
    if(log){si.flags=0x100;si.out=si.err=log;}
    if(!CreateProcessW(exe,cmd,0,0,!!log,log?0x08000000:0,0,dir,&si,&pi))return 0;
    *started=1;
    CloseHandle(pi.thread);
    if(WaitForSingleObject(pi.proc,~0u)==0)GetExitCodeProcess(pi.proc,&code);
    CloseHandle(pi.proc);
    return code==0;
}
void start(void){
    int argc=0;
    W **argv=CommandLineToArgvW(GetCommandLineW(),&argc);
    int test=argv&&argc==2&&!lstrcmpW(argv[1],L"--verify");
    if(!prepare()){
        if(!test)MessageBoxW(0,L"未找到 .NET Framework 4.x x64 编译器或压缩库。请检查 Windows 组件。",TITLE,16);
        ExitProcess(1);
    }
    if(!make_temp()){
        if(!test)MessageBoxW(0,L"无法创建独立临时目录，请检查 TEMP 路径和权限。",TITLE,16);
        ExitProcess(2);
    }
    path(app,dir,L"\\Setup21.exe");path(logpath,dir,L"\\Build21.txt");
    Security sa={sizeof(sa),0,1};
    H log=CreateFileW(logpath,0x40000000,1,&sa,1,128,0);
    int started=0;
    int extracted=log!=BAD&&unpack();
    int ok=extracted&&launch(compiler,log,&started);
    int built=ok;
    if(log!=BAD)CloseHandle(log);
    if(ok){
        path(cmd,L"\"",app);add(test?L"\" --verify":L"\" --setup");
        started=0;
        ok=launch(app,0,&started);
    }
    clean_inputs();
    DeleteFileW(app);
    if(ok||!extracted||(built&&started)){
        if(log!=BAD)DeleteFileW(logpath);
        RemoveDirectoryW(dir);
    }
    // The managed application reports its own preview errors. Avoid a second,
    // misleading compilation dialog on a non-zero exit from an already launched app.
    if(!ok&&!test&&!(built&&started)){
        if(!extracted)MessageBoxW(0,L"无法写入临时安装文件。请检查临时目录权限和可用空间。",TITLE,16);
        else if(built)MessageBoxW(0,L"已完成编译，但无法启动安装面板。请检查 Windows 应用运行限制。",TITLE,16);
        else if(!started)MessageBoxW(0,L"无法启动 .NET Framework 编译器。请检查 Windows 组件。",TITLE,16);
        else{
            path(cmd,L"编译未通过。请检查下列日志文件。\n\n",logpath);
            MessageBoxW(0,cmd,TITLE,16);
        }
    }
    ExitProcess(ok?0:3);
}
