"""Assemble setup, the license and an offline 30-photo album."""
import hashlib
from pathlib import Path
import subprocess as sp
import sys
import tempfile
import zipfile

here=Path(__file__).resolve().parent
root=here.parents[1]
build=root/'build'
sp.run([sys.executable,str(here/'build.py')],check=True)
app=build/'LivePhotoLab-2.1.0-rc.1-x64.exe'
dest=build/'LivePhoto-Lab-v2.1.0-rc.1-Windows-x64.zip'

def add(archive,name,data):
    item=zipfile.ZipInfo(name,(2026,12,30,0,0,0))
    item.external_attr=0o100644<<16
    archive.writestr(item,data,compress_type=zipfile.ZIP_DEFLATED)

with tempfile.TemporaryDirectory() as tmp:
    demo=Path(tmp)/'Demo'
    sp.run([sys.executable,str(here/'make_demo.py'),str(demo)],check=True)
    with zipfile.ZipFile(dest,'w') as z:
        add(z,app.name,app.read_bytes())
        for name in ['README.txt','LICENSE','NOTICE.md']:
            data=(root/name).read_bytes()
            if name=='README.txt':data=data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
            add(z,name,data)
        for file in sorted(demo.iterdir()):
            add(z,'Demo/'+file.name,file.read_bytes())
    with zipfile.ZipFile(dest) as z:
        assert z.testzip() is None and len(z.namelist())==34
        assert z.read(app.name)==app.read_bytes()
        for file in demo.iterdir():
            assert z.read('Demo/'+file.name)==file.read_bytes()
        z.extractall(Path(tmp)/'test')
    sp.run([sys.executable,str(root/'tests/verify21.py'),str(Path(tmp)/'test'/'Demo')],check=True)
digest=hashlib.sha256(dest.read_bytes()).hexdigest()
dest.with_suffix('.zip.sha256').write_bytes((digest+'  '+dest.name+'\n').encode('ascii'))
print(dest,digest)
