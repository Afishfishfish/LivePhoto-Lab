"""Cross-build the offline x64 setup on Debian 13. No SDK or external payload."""
from pathlib import Path
from ctypes import *
import subprocess as sp
import re, os, hashlib, json, tempfile, struct, shutil
here=Path(__file__).resolve().parent
root=here.parents[1]
dest=root/'build'/'LivePhotoLab-2.1.0-rc.1-x64.exe'
temp=tempfile.TemporaryDirectory(prefix="livp-setup-")
os.chdir(temp.name)
def run(*args):sp.run(args,check=True)

src=root/'Source'
dll=root/'extras/thumbnail/LivpThumb02.dll'
assert hashlib.sha256(dll.read_bytes()).hexdigest()=='7b7e6d33cd4caca521b7422ff453d0e850af05a6a26b99a8d9b1d41613f24052'
inputs=sorted(src.glob('*.cs'))+[src/'Mode4.xml',src/'Live.ico',src/'Sample.livp',dll]
line=next(s for s in (root/'01-Install.cmd').read_text().splitlines() if '/target:winexe' in s)
opts=line.split(' ',1)[1].split(' >')[0]
for skip in ('%LP21% ', '/noconfig ', '/lib:"%FW%" ', '/lib:"%FW%\\WPF" ', '/r:"%COMP%" ', 'Source\\', 'extras\\thumbnail\\'):
    opts=opts.replace(skip,'')
assert '%' not in opts and len(opts)<2000 and all(p.name in opts for p in inputs)
def wide(s):return 'L'+json.dumps(s)
with open('payload.h','w') as h:
    print('static const W options[]='+wide(opts)+';',file=h)
    print('static int save(const W*,const void*,D);',file=h)
    for i,p in enumerate(inputs):
        data=p.read_bytes()
        if p.suffix=='.cs':data=data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
        print('static const unsigned char part%d[]={'%i+','.join(map(str,data))+'};',file=h)
    print('static int unpack(void){',file=h)
    for i,p in enumerate(inputs):
        print('if(!save(%s,part%d,sizeof(part%d)))return 0;'%(wide('\\'+p.name),i,i),file=h)
    print('return 1;}\nstatic void clean_inputs(void);',file=h)
def resources():
    # Icons and asInvoker manifest. IMAGE_RESOURCE_DIRECTORY offsets are
    # relative to the beginning of .rsrc, leaf RVAs are fixed up by the linker.
    ico=(src/'Live.ico').read_bytes()
    cnt=struct.unpack_from('<H',ico,4)[0]
    group=ico[:6]
    entries={3:{},14:{},24:{1:{1033:b'''<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0"><assemblyIdentity name="LivePhotoLab.Bootstrap" version="2.1.0.10" type="win32" processorArchitecture="amd64"/><trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"><security><requestedPrivileges><requestedExecutionLevel level="asInvoker" uiAccess="false"/></requestedPrivileges></security></trustInfo></assembly>'''}}}
    for i in range(cnt):
        at=6+i*16
        size,pos=struct.unpack_from('<II',ico,at+8)
        entries[3][i+1]={1033:ico[pos:pos+size]}
        group+=ico[at:at+12]+struct.pack('<H',i+1)
    entries[14][1]={1033:group}
    lines=['.section .rsrc,"dr"','resroot:']
    payload=[]
    def emit(t,name):
        lines.append(name+':')
        if isinstance(t,bytes):
            lines.extend(['.rva '+name+'_blob','.long %d,0,0'%len(t)])
            payload.extend(['.balign 4',name+'_blob:','.byte '+','.join(map(str,t))])
            return
        lines.append('.long 0,0,0\n.short 0,%d'%len(t))
        for key,child in t.items():
            lines.append('.long %d,%s_%d-resroot+%d'%(key,name,key,0 if isinstance(child,bytes) else 0x80000000))
        for key,child in t.items():emit(child,name+'_'+str(key))
    emit(entries,'rootdir')
    return '\n'.join(lines+payload)+'\n'

c=(here/'setup.c').read_text()
c+='\nstatic void clean_inputs(void){\n'+''.join('path(file,dir,'+wide('\\'+p.name)+');DeleteFileW(file);\n' for p in inputs)+'}\n'
Path('setup.c').write_text(c)
run('gcc','-std=gnu17','-O2','-Wall','-fshort-wchar','-I.',f'-DINPUT_COUNT={len(inputs)}',
    str(root/'tests/setup_mock.c'),'-o','simulation')
for case in range(10):run('./simulation',str(case))
run('gcc',*'-std=gnu17 -Wall -Werror -fshort-wchar -Os -mabi=ms -mno-red-zone -maccumulate-outgoing-args -mno-sse -mno-mmx -fno-shrink-wrap -fno-builtin -ffreestanding -fno-stack-protector -fno-ident -fPIC -fvisibility=hidden -S'.split(),'setup.c','-o','code.s')
a=Path('code.s').read_text()
a=re.sub(r'(?m)^\s*\.(?:file|type|size|local|hidden|cfi_\w+|section\s+.note).*$', '',a)
a=re.sub(r'(?m)^\s*\.section\s+\.(data\.rel\.ro|rodata).*$', '\n.section .rdata,"dr"',a)
a=re.sub(r'(?m)^\s*\.section\s+\.data\.rel\.local.*$', '\n.data',a)
a=a.replace('.comm\tlive,4,4','.bss\n.balign 4\nlive: .zero 4').replace('@PLT','').replace('.align ','.balign ')
def unwind(m):
 body=m[2].splitlines()
 final=[f'.seh_proc {m[1]}',m[1]+':']
 last=0
 for line in body:
  final.append(line)
  if line.strip().startswith('pushq'):
   final.append('.seh_pushreg '+line.split()[1]);last=len(final)
  if line.strip().startswith('subq') and '%rsp' in line:
   final.append('.seh_stackalloc '+re.search(r'\$(\d+)',line)[1]);last=len(final)
 final.insert(last or 2,'.seh_endprologue')
 final.append('.seh_endproc')
 return '\n'.join(final)+'\n'
a=re.sub(r'(?ms)^([\w.]+):\s*\.LFB\d+:(.*?)^\.LFE\d+:',unwind,a)
assert a.count('.seh_proc ')>0
a+=resources()
Path('coff.s').write_text(a)
ll=CDLL('libLLVM-19.so')
p=c_void_p;s=c_char_p; i=c_int
def fun(name,out,*args):
 f=getattr(ll,'LLVM'+name);f.argtypes=args;f.restype=out;return f
for x in ['TargetInfo','Target','TargetMC','AsmParser','AsmPrinter']:fun('InitializeX86'+x,None)()
mod=fun('ModuleCreateWithName',p,s)(b'LabSetup')
triple=b'x86_64-pc-windows-msvc'
fun('SetTarget',None,p,s)(mod,triple)
fun('SetModuleInlineAsm2',None,p,s,c_size_t)(mod,a.encode(),len(a.encode()))
target=p();err=s()
assert not fun('GetTargetFromTriple',i,s,p,p)(triple,byref(target),byref(err))
mach=fun('CreateTargetMachine',p,p,s,s,s,i,i,i)(target,triple,b'generic',b'',2,0,0)
assert not fun('TargetMachineEmitToFile',i,p,p,s,i,p)(mach,mod,b'code.obj',1,byref(err)),err.value
libs=[]
for lib,syms in [
    ('KERNEL32','GetTempPathW GetWindowsDirectoryW GetFileAttributesW GetCommandLineW lstrcpyW lstrcatW lstrcmpW CreateDirectoryW RemoveDirectoryW DeleteFileW FindFirstFileW CreateFileW FindClose CloseHandle WriteFile CreateProcessW WaitForSingleObject GetExitCodeProcess ExitProcess'),
    ('SHELL32','CommandLineToArgvW SHGetFolderPathW'),('USER32','MessageBoxW'),('OLE32','CoCreateGuid')]:
 Path('import.def').write_text('LIBRARY '+lib+'.dll\nEXPORTS\n'+'\n'.join(syms.split())+'\n')
 Path('exports.s').write_text('.text\n'+''.join('.globl '+n+'\n'+n+': ret\n' for n in syms.split()))
 run('as','exports.s','-o','exports.o')
 run('objcopy','-O','pe-x86-64','exports.o','exports.obj')
 run('ld','-mi386pep','--dll','--out-implib',lib+'.a','-o','dummy.dll','import.def','exports.obj')
 libs.append(lib+'.a')

run('ld','-mi386pep','--subsystem','windows','--dynamicbase','--nxcompat','--high-entropy-va','--no-insert-timestamp','--entry','start','-s','-o','Setup.exe','code.obj',*libs)
dest.parent.mkdir(exist_ok=True)
image=Path('Setup.exe').read_bytes()
assert image.startswith(b'MZ') and b'asInvoker' in image and opts.encode('utf-16le') in image
for item in inputs:
    data=item.read_bytes()
    if item.suffix=='.cs':data=data.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')
    assert data in image,item.name
shutil.copyfile('Setup.exe',dest)
os.chdir(root)
temp.cleanup()
print(dest,hashlib.sha256(dest.read_bytes()).hexdigest())
