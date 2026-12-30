from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
import hashlib
root=Path(__file__).resolve().parents[1]
dest=root/'build/LivePhoto-Lab-v2.1.0-beta.1-Windows-x64.zip'
dest.parent.mkdir(exist_ok=True)
parts=[root/'LICENSE',root/'NOTICE.md',root/'extras/thumbnail/LivpThumb02.dll',root/'preview21/Run.cmd',root/'preview21/verify21.py',root/'preview21/MakeDemo.py']
parts+=list((root/'Source').glob('*.cs'))+list((root/'preview21').glob('*.cs'))
parts+=[root/'Source'/n for n in ['Live.ico','Mode4.xml','Sample.livp']]
parts+=[root/'Demo'/('%02d.%s'%(i,'livp' if i%4==0 or i in (1,13,25,30) else 'jpg' if i%2 else 'png')) for i in range(1,31)]
with ZipFile(dest,'w',ZIP_DEFLATED,compresslevel=9) as z:
    z.writestr('README-ZH.txt',(root/'preview21/README.md').read_text(encoding='utf8').replace('\n','\r\n').encode('utf-8-sig'))
    for p in sorted((root/'preview21/launch').glob('*.cmd')):
        z.writestr(p.name,p.read_text('ascii').replace('\n','\r\n').encode('ascii'))
    for p in parts:
        blob=p.read_bytes()
        if p.suffix in ['.cs','.cmd']:blob=blob.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
        z.writestr(p.relative_to(root).as_posix(),blob)
with ZipFile(dest) as z:
    assert not z.testzip()
    assert len([p for p in z.namelist() if p.startswith('Demo/')])==30
    assert not any(p.endswith('.exe') or 'Install.cmd' in p for p in z.namelist())
    assert hashlib.sha256(z.read('extras/thumbnail/LivpThumb02.dll')).hexdigest()=='7b7e6d33cd4caca521b7422ff453d0e850af05a6a26b99a8d9b1d41613f24052'
    for p in z.namelist():
        if p.endswith('.cmd'):assert z.read(p).isascii() and b'\n' not in z.read(p).replace(b'\r\n',b'')
print(dest,dest.stat().st_size,hashlib.sha256(dest.read_bytes()).hexdigest())
