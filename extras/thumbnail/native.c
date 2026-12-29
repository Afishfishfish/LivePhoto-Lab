// LivePhoto Lab: x64 stream-based thumbnail provider. ABI: Windows x64 only.
// IUnknown, IClassFactory, IInitializeWithStream and IThumbnailProvider.
// No paths, temp files, child processes, or network calls.
typedef void *P;
typedef int HR;
typedef HR (*Fn)();
#define call(x,k,...) ((*(Fn**)(x))[k])((x),##__VA_ARGS__)
#define release(x) do{if(x)call(x,2);}while(0)
extern P GetProcessHeap(void);
extern P HeapAlloc(P,unsigned,unsigned long long);
extern int HeapFree(P,unsigned,P);
static P alloc(unsigned n){return HeapAlloc(GetProcessHeap(),8,n);}
static void drop(P p){if(p)HeapFree(GetProcessHeap(),0,p);}
static int readAt(P f,unsigned off,void *p,unsigned n){
    unsigned r=0;
    return call(f,5,(unsigned long long)off,0,(P)0)>=0&&call(f,3,p,n,&r)>=0&&r==n;
}
#include "cover.h"
typedef struct {U a;unsigned short b,c;B d[8];} ID;
#define FAIL ((HR)0x80004005)
#define NO ((HR)0x80004002)
#define BAD ((HR)0x80070057)
static const ID CLS={0xb90be32f,0xb4aa,0x4094,{0xb6,0x5f,0x63,0xdd,0x55,0x91,0xcb,0x22}};
static const ID UNK={0,0,0,{192,0,0,0,0,0,0,70}};
static const ID CF={1,0,0,{192,0,0,0,0,0,0,70}};
static const ID INIT={0xb824b49d,0x22ac,0x4161,{0xac,0x8a,0x99,0x16,0xe8,0xfa,0x3f,0x7f}};
static const ID THUMB={0xe357fccd,0xa995,0x4576,{0xb0,0x1f,0x23,0x46,0x30,0x15,0x4e,0x96}};
static const ID BGR={0x6fddc324,0x4e03,0x4bfe,{0xb1,0x85,0x3d,0x77,0x76,0x8d,0xc9,0x0e}};
static const ID FACT={0xcacaf262,0x9370,0x4615,{0xa1,0x3b,0x9f,0x55,0x39,0xda,0x4c,0x0a}};
static const ID IIDFACT={0xec5ec8a9,0xc395,0x4314,{0x9c,0x77,0x54,0xd7,0xa9,0x35,0xff,0x70}};
static int eq(const ID *a,const ID *b){
    for(int i=0;i<16;i++)if(((const B*)a)[i]!=((const B*)b)[i])return 0;
    return 1;
}
extern P SHCreateMemStream(const B*,U);
extern HR CoCreateInstance(const ID*,P,U,const ID*,P*);
extern HR WICConvertBitmapSource(const ID*,P,P*);
extern P CreateDIBSection(P,const void*,U,P*,P,U);
extern int DeleteObject(P);
static U ex16(const B *p,int le){return le?w16(p):p[0]*256u+p[1];}
static U ex32(const B *p,int le){return le?w32(p):ex16(p,0)*65536u+ex16(p+2,0);}
static U orientation(const B *p,U n){
    static const B modes[9]={0,0,8,2,16,9,1,11,3};
    if(w16(p)!=0xd8ff)return 0;
    for(U i=2;i+18<n&&p[i]==255;){
        U size=ex16(p+i+2,0);
        if(size<2||i+2+size>n||p[i+1]==218)return 0;
        if(p[i+1]==225&&size>=18&&w32(p+i+4)==0x66697845){
            const B *t=p+i+10;int le=t[0]=='I';U end=size-8,off=ex32(t+4,le);
            if(off>end-2)return 0;
            U num=ex16(t+off,le);off+=2;
            for(U j=0;j<num&&off+12<=end;j++,off+=12)if(ex16(t+off,le)==274){
                U x=ex16(t+off+8,le);return x<=8?modes[x]:0;
            }
            break;
        }
        i+=2+size;
    }
    return 0;
}
static HR decode(B *p,U n,U cx,P *bmp){
    P fac=0,stream=0,dec=0,frame=0,scale=0,rot=0,rgb=0,bits=0,source=0,bitmap=0;
    HR hr=FAIL;U w=0,h=0;
#define TRY(z) do{hr=(z);if(hr<0)goto done;}while(0)
    if(!(stream=SHCreateMemStream(p,n)))goto done;
    TRY(CoCreateInstance(&FACT,0,1,&IIDFACT,&fac));
    TRY(call(fac,4,stream,(P)0,0,&dec));  // CreateDecoderFromStream
    TRY(call(dec,13,0,&frame));           // GetFrame
    TRY(call(frame,3,&w,&h));
    if(!w||!h||w>65535||h>65535||(Q)w*h>100000000){hr=BAD;goto done;}
    source=frame;
    if(w>cx||h>cx){
        U max=w>h?w:h;w=(w*cx+max/2)/max;h=(h*cx+max/2)/max;if(!w)w=1;if(!h)h=1;
        TRY(call(fac,11,&scale));TRY(call(scale,8,frame,w,h,2));source=scale;
    }
    U mode=orientation(p,n);
    if(mode){
        TRY(call(fac,13,&rot));TRY(call(rot,8,source,mode));source=rot;
        TRY(call(rot,3,&w,&h));
    }
    if(!w||!h||w>cx||h>cx){hr=FAIL;goto done;}
    TRY(WICConvertBitmapSource(&BGR,source,&rgb));
    U info[12]={40,w,0u-h,0x00200001,0,w*h*4,0,0,0,0,0,0};
    bitmap=CreateDIBSection(0,info,0,&bits,0,0);
    if(!bitmap||!bits){hr=FAIL;goto done;}
    TRY(call(rgb,7,(P)0,4*w,4*w*h,bits));
    *bmp=bitmap;bitmap=0;hr=0;
done:
    if(bitmap)DeleteObject(bitmap);
    release(rgb);release(rot);release(scale);release(frame);release(dec);release(stream);release(fac);
    return hr;
}
static int live;
typedef struct Obj Obj;
typedef struct {const Fn *vt;Obj *obj;} Face;
struct Obj {Face a,b;int refs;U n;B *data;};
static int add(Face *x){return __sync_add_and_fetch(&x->obj->refs,1);}
static int del(Face *x){
    Obj *o=x->obj;int n=__sync_sub_and_fetch(&o->refs,1);
    if(!n){drop(o->data);drop(o);__sync_sub_and_fetch(&live,1);}
    return n;
}
static HR query(Face *x,const ID *id,P *out){
    if(!id||!out)return BAD;
    *out=0;Obj *o=x->obj;
    if(eq(id,&UNK)||eq(id,&THUMB))*out=&o->a;
    else if(eq(id,&INIT))*out=&o->b;
    else return NO;
    add(x);return 0;
}
static HR init(Face *x,P s,U mode){
    (void)mode;Obj *o=x->obj;if(!s||o->data)return BAD;
    Q n=0;if(call(s,5,(Q)0,2,&n)<0||!n){
        Q st[16]={0};if(call(s,12,st,1)<0)return FAIL;n=st[2];
    }
    if(n>268435456)return BAD;
    o->data=cover(s,(U)n,&o->n);return o->data?0:(HR)0x8007000d;
}
static HR get(Face *x,U size,P *out,U *alpha){
    if(!out||!alpha||!size)return BAD;
    *out=0;*alpha=1;Obj *o=x->obj;
    return o->data?decode(o->data,o->n,size>1024?1024:size,out):FAIL;
}
static const Fn tv[]={query,add,del,get},iv[]={query,add,del,init};
static HR make(P f,P outer,const ID *id,P *out){
    (void)f;if(!id||!out)return BAD;*out=0;if(outer)return (HR)0x80040110;
    Obj *o=alloc(sizeof(Obj));if(!o)return (HR)0x8007000e;
    __sync_add_and_fetch(&live,1);o->refs=1;
    o->a.vt=tv;o->a.obj=o;o->b.vt=iv;o->b.obj=o;
    HR hr=query(&o->a,id,out);del(&o->a);return hr;
}
static int fa(P p){(void)p;__sync_add_and_fetch(&live,1);return 2;}
static int fr(P p){(void)p;__sync_sub_and_fetch(&live,1);return 1;}
static HR lock(P f,int yes){if(yes)fa(f);else fr(f);return 0;}
static HR fq(P f,const ID *id,P *out){
    if(!out||!id)return BAD;*out=0;
    if(!eq(id,&UNK)&&!eq(id,&CF))return NO;
    *out=f;fa(f);return 0;
}
static const Fn fv[]={fq,fa,fr,make,lock};
static const Fn *factory=fv;
HR DllCanUnloadNow(void){return __atomic_load_n(&live,__ATOMIC_SEQ_CST)!=0;}
HR DllGetClassObject(const ID *c,const ID *id,P *out){
    if(!out||!c)return BAD;*out=0;
    return eq(c,&CLS)?fq(&factory,id,out):(HR)0x80040111;
}
