// Exercise the bootstrap with mocked Windows APIs, without launching any processes.
#include <assert.h>
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include "setup.c"

static int mode, launches, writes, deleted, alerts, removed;
static const W *expect=L"C:\\Temp Folder\\LivePhotoLab-000102030405060708090a0b0c0d0e0f";
int lstrcmpW(const W*a,const W*b){while(*a&&*a==*b){a++;b++;}return *a-*b;}
W *lstrcpyW(W*a,const W*b){W*d=a;while((*a++=*b++));return d;}
W *lstrcatW(W*a,const W*b){W*d=a;while(*a)a++;lstrcpyW(a,b);return d;}
static int contains(const W*s,const W*t){
    for(;*s;s++){
        int i=0;while(t[i]&&s[i]==t[i])i++;
        if(!t[i])return 1;
    }
    return 0;
}
D GetTempPathW(D n,W*b){lstrcpyW(b,L"C:\\Temp Folder\\");return 15;}
D GetWindowsDirectoryW(W*b,D n){lstrcpyW(b,L"C:\\Windows");return 10;}
int SHGetFolderPathW(H h,int id,H token,D flags,W*buf){
    if(id==0x2a&&mode==9)return -1;
    lstrcpyW(buf,id==0x2a?L"C:\\Program Files (x86)":L"C:\\Program Files");
    return 0;
}
D GetFileAttributesW(const W*s){
    if(mode==8&&contains(s,L"winfsp-msil.dll"))return ~0u;
    if(mode==3)return ~0u;
    return (mode==1&&contains(s,L"Framework64\\v4.0.30319\\System.IO.Compression"))?~0u:128;
}
W *GetCommandLineW(void){return L"setup";}
W **CommandLineToArgvW(W*s,int*argc){static W*args[]={L"setup",L"--verify"};*argc=mode==1?2:1;return args;}
int CreateDirectoryW(const W*s,H h){assert(!lstrcmpW(s,expect));return 1;}
int RemoveDirectoryW(const W*s){assert(!lstrcmpW(s,expect));removed++;return 1;}
int DeleteFileW(const W*s){assert(contains(s,expect));deleted++;return 1;}
H FindFirstFileW(const W*s,FindData*f){
    assert(contains(s,L"GAC_MSIL\\System.IO.Compression\\v4.0_*"));
    lstrcpyW(f->name,L"v4.0_4.0.0.0__000");return f;
}
int FindClose(H h){return 1;}
H CreateFileW(const W*s,D access,D share,Security*sa,D creation,D attr,H template){
    assert(creation==1&&contains(s,expect));
    if(sa)assert(sa->inherit&&contains(s,L"\\Build21.txt"));
    return (H)1;
}
int CloseHandle(H h){return 1;}
int WriteFile(H h,const void*buf,D n,D*sent,H overlapped){assert(n>0);*sent=n;writes++;return mode!=4;}
int CreateProcessW(const W*exe,W*line,H a,H b,int inherit,D flags,H env,const W*cwd,Startup*si,Process*pi){
    assert(!lstrcmpW(cwd,expect)&&si->size==104);
    if(!launches++){
        assert(inherit==1&&si->out==si->err&&si->out);
        assert(contains(exe,L"\\Framework64\\v4.0.30319\\csc.exe"));
        assert(contains(line,L"\" /noconfig /lib:\"")&&contains(line,L" /out:Setup21.exe "));
        assert(contains(line,L"/resource:LivpThumb02.dll,Lab.Native"));
        if(mode==8)assert(!contains(line,L"STREAM21"));
        else if(mode==9)assert(contains(line,L"/define:STREAM21 /r:\"C:\\Program Files\\WinFsp\\bin\\winfsp-msil.dll\""));
        else assert(contains(line,L"/define:STREAM21 /r:\"C:\\Program Files (x86)\\WinFsp\\bin\\winfsp-msil.dll\""));
        if(mode==1)assert(contains(line,L"v4.0_4.0.0.0__000\\System.IO.Compression.dll\""));
    }else{
        assert(!inherit&&contains(exe,expect)&&contains(line,mode==1?L"\" --verify":L"\" --setup"));
    }
    if((mode==6&&launches==2)||mode==7)return 0;
    pi->proc=pi->thread=(H)1;
    return 1;
}
D WaitForSingleObject(H h,D ms){return 0;}
int GetExitCodeProcess(H h,D *code){*code=mode==2||(mode==5&&launches==2)?1:0;return 1;}
int CoCreateGuid(void*p){for(int i=0;i<16;i++)((unsigned char*)p)[i]=i;return 0;}
int MessageBoxW(H h,const W*msg,const W*title,D flags){alerts++;return 1;}
void ExitProcess(D status){
    if(mode<2||mode>=8)assert(!status&&launches==2&&writes==INPUT_COUNT&&deleted==INPUT_COUNT+2&&removed==1&&!alerts);
    else{
        assert(status&&alerts==(mode==5?0:1)&&removed==(mode==4||mode==5));
        if(mode==5)assert(launches==2&&deleted==INPUT_COUNT+2);
        if(mode==6)assert(launches==2);
        if(mode==7)assert(launches==1);
        if(mode==2)assert(launches==1&&deleted==INPUT_COUNT+1);
        if(mode==3)assert(!writes&&!launches&&!deleted);
        if(mode==4)assert(writes==1&&!launches);
    }
    printf("setup simulation %d passed\n",mode);
    exit(0);
}
int main(int argc,char**argv){assert(argc==2);mode=atoi(argv[1]);start();}
