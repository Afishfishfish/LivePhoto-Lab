"""Assemble setup, the license and two offline test albums."""
import hashlib
import io
from pathlib import Path
import subprocess as sp
import sys
import tempfile
import zipfile

here=Path(__file__).resolve().parent
root=here.parents[1]
build=root/'build'
sp.run([sys.executable,str(here/'build.py')],check=True)
app=build/'LivePhotoLab-2.0.0-x64.exe'
dest=build/'LivePhoto-Lab-v2.0.0-Windows-x64.zip'

def add(archive,name,data):
    item=zipfile.ZipInfo(name,(2026,12,29,0,0,0))
    item.external_attr=0o100644<<16
    archive.writestr(item,data,compress_type=zipfile.ZIP_DEFLATED)

def sample(i,background,accent,kind="MOTION",total=3):
    # The three original silent clips make navigation and replay easy to distinguish.
    font='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
    filters=(
        f"drawbox=x=48:y=44:w=6:h=22:color={accent}:t=fill,"
        f"drawtext=fontfile={font}:text='LIVEPHOTO  /  LAB':fontsize=18:x=68:y=43:fontcolor=white,"
        f"drawtext=fontfile={font}:text='0{i}':fontsize=148:x=(w-tw)/2:y=120:fontcolor=white,"
        f"drawbox=x=160:y=350:w=480:h=3:color=white@0.3:t=fill,"
        f"drawtext=fontfile={font}:text='●':fontsize=26:x='150+240*(1-cos(PI*t))':y=341:fontcolor={accent},"
        f"drawtext=fontfile={font}:text='{kind}     /     0{i}   OF   0{total}':fontsize=15:x=(w-tw)/2:y=386:fontcolor={accent},format=yuv420p")
    with tempfile.TemporaryDirectory() as path:
        mov=Path(path)/'Live.mov'
        jpg=Path(path)/'Live.jpg'
        if kind in ('JPG','PNG'):
            out=Path(path)/('card.'+kind.lower())
            sp.run(['ffmpeg','-v','error','-f','lavfi','-i',f'color=c={background}:s=800x450',
                    '-vf',filters,'-frames:v','1','-threads','1','-q:v','2',out],check=True)
            return out.read_bytes()
        sp.run(['ffmpeg','-v','error','-f','lavfi','-i',f'color=c={background}:s=800x450:r=24:d=2','-vf',filters,
                '-c:v','libx264','-threads','2','-pix_fmt','yuv420p','-movflags','+faststart','-crf','17',mov],check=True)
        sp.run(['ffmpeg','-v','error','-i',mov,'-frames:v','1','-q:v','2',jpg],check=True)
        sp.run(['ffmpeg','-v','error','-xerror','-i',mov,'-f','null','-'],check=True)
        stream=io.BytesIO()
        with zipfile.ZipFile(stream,'w') as a:
            for p in (jpg,mov):add(a,p.name,p.read_bytes())
        return stream.getvalue()

with zipfile.ZipFile(dest,'w') as z:
    add(z,app.name,app.read_bytes())
    for name in ['README.txt','LICENSE','NOTICE.md']:
        data=(root/name).read_bytes()
        if name=='README.txt':data=data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
        add(z,name,data)
    for i,(bg,accent) in enumerate([('0x0e3542','0x66edd4'),('0x3b275a','0xffb2d6'),('0x773727','0xffdb86')],1):
        add(z,f'Samples/0{i}-H264.livp',sample(i,bg,accent))
    for i,(kind,bg,accent) in enumerate([('JPG','0x0e3542','0x66edd4'),('LIVP','0x3b275a','0xffb2d6'),
                                         ('PNG','0x773727','0xffdb86')],1):
        add(z,f'Mixed/0{i}.{kind.lower()}',sample(i,bg,accent,kind,4))
    add(z,'Mixed/04.heic',(root/'examples/LIVE.heic').read_bytes())
with zipfile.ZipFile(dest) as z:
    assert z.testzip() is None and len(z.namelist())==11
    assert z.read('Mixed/01.jpg')[:3]==bytes.fromhex('ffd8ff')
    assert z.read('Mixed/03.png')[:8]==bytes.fromhex('89504e470d0a1a0a')
    assert z.read('Mixed/04.heic')[4:8]==b'ftyp'
    assert z.read(app.name)==app.read_bytes()
    for name in z.namelist():
        if name.endswith('.livp'):
            with zipfile.ZipFile(io.BytesIO(z.read(name))) as photo:
                assert photo.testzip() is None and set(photo.namelist())=={'Live.jpg','Live.mov'}
                assert photo.read('Live.mov')[4:12]==b'ftypqt  '
digest=hashlib.sha256(dest.read_bytes()).hexdigest()
dest.with_suffix('.zip.sha256').write_bytes((digest+'  '+dest.name+'\n').encode('ascii'))
print(dest,digest)
