// Bounded, memory-only single-cover reader: classic ZIP store / raw DEFLATE.
// The caller supplies exactly the requested slices via readAt. No filesystem paths.
typedef unsigned char B;
typedef unsigned int U;
typedef unsigned long long Q;
typedef struct {const B *p; U n,i;} Bits;
typedef struct {unsigned short count[16],order[288];} Tree;
static int take(Bits *s,U n){
    if(!n)return 0;
    if(n>16||s->i+n>s->n*8u)return -1;
    U j=s->i>>3,v=s->p[j];
    if(j+1<s->n)v|=(U)s->p[j+1]<<8;
    if(j+2<s->n)v|=(U)s->p[j+2]<<16;
    v>>=s->i&7;s->i+=n;return (int)(v&((1u<<n)-1));
}
static int tree(Tree *t,const B *l,int n){
    int start[16]={0},left=1;
    for(int i=0;i<16;i++)t->count[i]=0;
    for(int i=0;i<n;i++)if(l[i])t->count[l[i]]++;
    for(int i=1;i<16;i++){
        left=left*2-t->count[i];if(left<0)return 0;
        start[i]=start[i-1]+t->count[i-1];
    }
    for(int i=0;i<n;i++)if(l[i])t->order[start[l[i]]++]=i;
    return 1;
}
static int symbol(Bits *s,Tree *t){
    int v=0,k=0;
    for(int i=1;i<=15;i++){
        int b=take(s,1);if(b<0)return -1;v=v*2+b;
        if(v<t->count[i])return t->order[k+v];
        v-=t->count[i];k+=t->count[i];
    }
    return -1;
}
static int unpack(const B *src,U n,B *out,U limit){
    static const B perm[]={16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15};
    static const unsigned short base[]={3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258};
    Bits s={src,n,0};int last,blocks=0;U pos=0;
    do{
        if(++blocks>65536)return 0;
        last=take(&s,1);int kind=take(&s,2);if(kind<0||kind==3)return 0;
        if(!kind){
            s.i=(s.i+7)&~7u;int m=take(&s,16);
            if(m<0||take(&s,16)!=(m^65535)||(U)m>limit-pos||s.i/8+(U)m>n)return 0;
            while(m--){out[pos++]=src[s.i/8];s.i+=8;}
            continue;
        }
        Tree a,d;B lens[320];int nl=288,nd=32;
        if(kind==1){
            for(int i=0;i<320;i++)lens[i]=i<144?8:i<256?9:i<280?7:i<288?8:5;
        }else{
            nl=take(&s,5)+257;nd=take(&s,5)+1;int nc=take(&s,4)+4;
            if(nl<257||nl>286||nd<1||nc<4)return 0;
            B cl[19]={0};
            for(int i=0;i<nc;i++){int x=take(&s,3);if(x<0)return 0;cl[perm[i]]=x;}
            if(!tree(&a,cl,19))return 0;
            for(int i=0;i<nl+nd;){
                int c=symbol(&s,&a);if(c<0)return 0;
                if(c<16){lens[i++]=c;continue;}
                if(c==16&&!i)return 0;
                int r=take(&s,c==16?2:c==17?3:7);if(r<0)return 0;
                r+=c==18?11:3;if(r>nl+nd-i)return 0;
                B x=c==16?lens[i-1]:0;while(r--)lens[i++]=x;
            }
        }
        if(!lens[256]||!tree(&a,lens,nl)||!tree(&d,lens+nl,nd))return 0;
        for(;;){
            int c=symbol(&s,&a);if(c<0||c>285)return 0;
            if(c==256)break;
            if(c<256){if(pos==limit)return 0;out[pos++]=(B)c;continue;}
            c-=257;int ex=take(&s,c<8||c==28?0:c/4-1);if(ex<0)return 0;
            U len=base[c]+ex;
            int ds=symbol(&s,&d);if(ds<0||ds>29)return 0;
            int shift=ds<4?0:ds/2-1;ex=take(&s,shift);if(ex<0)return 0;
            U dist=(ds<4?ds:((2+(ds&1))<<shift))+1+ex;
            if(dist>pos||len>limit-pos)return 0;
            while(len--){out[pos]=out[pos-dist];pos++;}
        }
    }while(!last);
    return pos==limit;
}
static U w16(const B *p){return p[0]|(U)p[1]<<8;}
static U w32(const B *p){return w16(p)|w16(p+2)<<16;}
static int suffix(const B *p,U n,const char *s,U k){
    if(n<k)return 0;
    for(U i=0;i<k;i++)if((p[n-k+i]|32)!=s[i])return 0;
    return 1;
}
static U checksum(const B *p,U n){
    U table[256],c=~0u;
    for(U i=0;i<256;i++){U x=i;for(int j=0;j<8;j++)x=(x>>1)^((0u-(x&1))&0xedb88320u);table[i]=x;}
    for(U i=0;i<n;i++)c=table[(c^p[i])&255]^(c>>8);
    return ~c;
}
static B *cover(void *stream,U size,U *len){
    U tail=size<65557?size:65557;
    if(size<22||size>268435456)return 0;
    B *buf=alloc(tail), *result=0,*zip=0;
    if(!buf||!readAt(stream,size-tail,buf,tail))goto done;
    int i=(int)tail-22;
    for(;i>=0;i--)if(w32(buf+i)==0x06054b50u&&i+22+w16(buf+i+20)==tail)break;
    if(i<0||w32(buf+i+4))goto done;
    U count=w16(buf+i+10),bytes=w32(buf+i+12),off=w32(buf+i+16);
    if(!count||count>128||bytes>262144||off>=size||bytes>size-off||bytes<count*46u)goto done;
    drop(buf);buf=alloc(bytes);if(!buf||!readAt(stream,off,buf,bytes))goto done;
    U pos=0,best=0,packed=0,loc=0,crc=0,method=0;
    for(U j=0;j<count;j++){
        if(bytes-pos<46||w32(buf+pos)!=0x02014b50)goto done;
        B *e=buf+pos,*name=e+46;U n=w16(e+28),total=46+n+w16(e+30)+w16(e+32);
        if(total>bytes-pos)goto done;
        pos+=total;U raw=w32(e+24),m=w16(e+10);
        if(n<5||raw<=best||raw>50331648||w16(e+8)&1||(m!=0&&m!=8))continue;
        if(name[0]=='.'||(n>9&&w32(name)==0x414d5f5f))continue;
        int hidden=0;for(U k=1;k<n;k++)if((name[k-1]=='/'||name[k-1]==92)&&name[k]=='.')hidden=1;
        if(hidden)continue;
        if(suffix(name,n,".jpg",4)||suffix(name,n,".jpeg",5)||suffix(name,n,".heic",5)||suffix(name,n,".heif",5)||suffix(name,n,".png",4)){
            best=raw;packed=w32(e+20);loc=w32(e+42);crc=w32(e+16);method=m;
        }
    }
    B h[30];
    if(best<12||packed>51380224||!packed||loc>size-30||!readAt(stream,loc,h,30)||w32(h)!=0x04034b50||w16(h+8)!=method)goto done;
    loc+=30+w16(h+26)+w16(h+28);
    if(loc>off||packed>off-loc||(!method&&packed!=best))goto done;
    B *out=alloc(best);if(!out)goto done;
    if(method){
        zip=alloc(packed);
        if(!zip||!readAt(stream,loc,zip,packed)||!unpack(zip,packed,out,best))goto bad;
    }else if(!readAt(stream,loc,out,best))goto bad;
    if(!(w16(out)==0xd8ff||w32(out)==0x474e5089||w32(out+4)==0x70797466)||checksum(out,best)!=crc)goto bad;
    result=out;*len=best;goto done;
bad:drop(out);
done:drop(buf);drop(zip);return result;
}
