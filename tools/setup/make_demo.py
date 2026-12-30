"""Create an original numbered, silent mixed album with LIVP pairs at page boundaries."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import sys,zipfile,subprocess,tempfile
root=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]/'build'/'Demo'
root.mkdir(parents=True,exist_ok=False)
def make(i):
    ext='livp' if (i%4==0 or i in [1,13,25,30]) else 'jpg' if i%2 else 'png'
    f=root/('%02d.%s'%(i,ext))
    bg={'livp':'0x122849','jpg':'0x3a264f','png':'0x793927'}[ext]
    color={'livp':'0x5cf1cf','jpg':'0xffabd6','png':'0xffd072'}[ext]
    font='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
    def label(text,x,y,size,c):
        return "drawtext=fontfile="+font+":text='"+text+"':x='"+x+"':y="+str(y)+":fontsize="+str(size)+":fontcolor="+c
    effects=','.join(['drawbox=x=42:y=35:w=7:h=22:color='+color+':t=fill',label('LIVEPHOTO LAB   /   2.1','61',36,18,'white'),label(ext.upper(),'w-tw-42',36,18,color),label(str(i).zfill(2),'(w-tw)/2',118,154,'white'),'drawbox=x=168:y=334:w=464:h=4:color=white@0.30:t=fill',label('●','156+232*(1-cos(PI*t))' if ext=='livp' else str(156+int(464*(i-1)/29)),324,28,color),label('MIXED     /     %02d  OF  30'%i,'(w-tw)/2',380,18,color),'format=yuv420p'])
    def render(path,movie):
        subprocess.run(['ffmpeg','-v','error','-y','-f','lavfi','-i',f'color=c={bg}:s=800x450:r=20:d=2','-vf',effects,'-threads','1']+(['-c:v','libx264','-crf','16','-movflags','+faststart'] if movie else ['-frames:v','1','-q:v','2'])+[path],check=True)
    if ext=='livp':
        with tempfile.TemporaryDirectory() as td,zipfile.ZipFile(f,'w',zipfile.ZIP_DEFLATED) as z:
            for suffix in ('jpg','mov'):
                p=Path(td)/('Live.'+suffix)
                render(p,suffix=='mov')
                z.writestr(zipfile.ZipInfo(p.name,(2026,12,30,0,0,0)),p.read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
    else:render(f,False)
with ThreadPoolExecutor(max_workers=3) as pool:list(pool.map(make,range(1,31)))
