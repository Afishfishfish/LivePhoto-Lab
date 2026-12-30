"""Run portable fixture checks and independently verify range arithmetic."""
import sys,zipfile,re,subprocess as sp,hashlib,struct,random
from pathlib import Path
base=Path(__file__).resolve().parents[1]
folder=Path(sys.argv[1]) if len(sys.argv)>1 else base/'build'/'Demo'
files=sorted(folder.glob('*'))
assert len(files)==30
rng=random.Random(21)
count=0
for i,p in enumerate(files,1):
    assert p.stem==str(i).zfill(2)
    if i in [12,13,24,25]:assert p.suffix=='.livp'
    if p.suffix=='.livp':
        with zipfile.ZipFile(p) as z:
            assert z.testzip()==None
            jpg=z.read('Live.jpg')
            mov=z.read('Live.mov')
            assert mov[4:12]==b'ftypqt  ' and jpg[:2]==b'\xff\xd8' and jpg[-2:]==b'\xff\xd9'
            sp.run(['ffmpeg','-v','error','-xerror','-i','pipe:0','-f','null','-'],input=jpg,check=True)
            pos=2
            while jpg[pos]==255 and 224<=jpg[pos+1]<=239:
                pos+=2+int.from_bytes(jpg[pos+2:pos+4],'big')
            def convert(x):
                meta=b'http://ns.adobe.com/xap/1.0/\0'+(base/'Source/Mode4.xml').read_bytes().replace(b'@SIZE@',str(len(mov)).encode()).replace(b'@MIME@',b'video/quicktime')
                return x[:pos]+b'\xff\xe1'+struct.pack('>H',len(meta)+2)+meta+x[pos:]
            stub=jpg[:pos+2]+bytes(6)+b'\xff\xd9'
            head=convert(jpg)
            assert len(convert(stub))+len(jpg)-len(stub)==len(head)
            joined=head+mov
            for start in [0,len(head)-1,len(head),len(joined)-1,len(joined),len(joined)+1]+[rng.randint(0,len(joined)) for _ in range(1000)]:
                size=rng.randint(1,100000)
                size=max(0,min(size,len(joined)-start))
                first=min(size,max(0,len(head)-start))
                result=head[start:start+first]
                if first<size:result+=mov[start+first-len(head):start+size-len(head)]
                assert result==joined[start:start+size]
            sp.run(['ffmpeg','-v','error','-xerror','-i','pipe:0','-f','null','-'],input=mov,check=True)
            count+=1
    else:sp.run(['ffmpeg','-v','error','-xerror','-i',p,'-f','null','-'],check=True)
assert count==11
print('30 samples decoded, 11 LIVP,',count*1006,'independent range checks')
code=(base/'01-Install.cmd').read_text('ascii')
for f in re.findall(r'Source\\[a-zA-Z0-9]+\.cs',code):
    assert (base/f.replace('\\','/')).exists()
for p in (base/'Source').glob('*.cs'):assert 'Source\\'+p.name in code
assert 'push ' not in code and 'Remove-Appx' not in code
print('Build inputs checked')
