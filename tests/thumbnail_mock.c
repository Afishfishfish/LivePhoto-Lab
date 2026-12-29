#include <stdio.h>
#include <assert.h>
#include <stdlib.h>
#include <string.h>
#include "../extras/thumbnail/native.c"
P GetProcessHeap(void){return 0;}
P HeapAlloc(P p,U f,Q n){return calloc(1,n);}
int HeapFree(P p,U f,P b){free(b);return 1;}
typedef struct{Fn *v;Q pos,size;B *p;} Input;
static int seek(Input *s,Q n,U org,Q *r){s->pos=(org==2?s->size:0)+n;if(r)*r=s->pos;return 0;}
static int rd(Input *s,P dst,U n,U *r){if(s->pos+n>s->size)return -1;memcpy(dst,s->p+s->pos,n);s->pos+=n;*r=n;return 0;}
static int noop(){return 0;}
static int extent(P f,U *w,U *h){*w=960;*h=540;return 0;}
static int pixels(P f,P rect,U stride,U n,P dst){assert(stride==1024&&n==147456);memset(dst,111,n);return 0;}
static int output(P f,P *out){*out=f;return 0;}
static int first(P f,U index,P *out){*out=f;return 0;}
static int decoder(P f,P s,P vendor,U x,P *out){*out=f;return 0;}
static Fn handlers[]={0,0,noop,extent,decoder,0,0,pixels,noop,0,0,output,0,first};
static Fn *obj=handlers;
static Fn streamV[]={0,0,noop,rd,0,seek};
P SHCreateMemStream(const B *p,U n){assert(n>1000);return &obj;}
HR CoCreateInstance(const ID *a,P b,U c,const ID *d,P *out){*out=&obj;return 0;}
HR WICConvertBitmapSource(const ID *t,P source,P *out){*out=&obj;return 0;}
P CreateDIBSection(P dc,const void *info,U mode,P *bits,P h,U off){return *bits=malloc(((U*)info)[5]);}
int DeleteObject(P b){free(b);return 1;}
int main(int argc,char **argv){
 for(int i=1;i<argc;i++){
 FILE *f=fopen(argv[i],"rb");assert(f);fseek(f,0,SEEK_END);U n=ftell(f);rewind(f);
 B *buf=malloc(n);assert(fread(buf,1,n,f)==n);fclose(f);
 Input in={streamV,0,n,buf};
 P cf=0,provider=0,initFace=0,bmp=0;U alpha=0;
 assert(DllCanUnloadNow()==0);
 assert(DllGetClassObject(&CLS,&CF,&cf)==0);
 assert(call(cf,3,(P)0,&THUMB,&provider)==0);release(cf);assert(DllCanUnloadNow()==1);
 assert(call(provider,0,&INIT,&initFace)==0);
 assert(call(initFace,3,&in,0)==0);release(initFace);
 assert(call(provider,3,256,&bmp,&alpha)==0);assert(alpha==1&&((B*)bmp)[147455]==111);
 DeleteObject(bmp);release(provider);assert(DllCanUnloadNow()==0);free(buf);printf("mock pass %s\n",argv[i]);
 }
}
