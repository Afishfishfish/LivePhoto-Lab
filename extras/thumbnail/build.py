from ctypes import *
import subprocess as sp,re
from pathlib import Path
# Only build in a private temporary directory. Never register the DLL.
import os, tempfile, shutil, hashlib
here = Path(__file__).resolve().parent
dest = here.parents[1] / 'build' / 'LivpThumb02.dll'
temp = tempfile.TemporaryDirectory(prefix='livephoto-native-')
os.chdir(temp.name)
def run(*args):sp.run(args,check=True)
run('gcc',*'-std=gnu17 -Os -mabi=ms -mno-red-zone -maccumulate-outgoing-args -mno-sse -mno-mmx -fno-shrink-wrap -fno-builtin -ffreestanding -fno-stack-protector -fno-ident -fno-pie -fPIC -fvisibility=hidden -S'.split(),str(here / 'native.c'),'-o','code.s')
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
assert a.count('.seh_proc ')==22
Path('coff.s').write_text(a)
ll=CDLL('libLLVM-19.so')
p=c_void_p;s=c_char_p; i=c_int
def fun(name,out,*args):
 f=getattr(ll,'LLVM'+name);f.argtypes=args;f.restype=out;return f
for x in ['TargetInfo','Target','TargetMC','AsmParser','AsmPrinter']:fun('InitializeX86'+x,None)()
mod=fun('ModuleCreateWithName',p,s)(b'LivpThumb')
triple=b'x86_64-pc-windows-msvc'
fun('SetTarget',None,p,s)(mod,triple)
fun('SetModuleInlineAsm2',None,p,s,c_size_t)(mod,a.encode(),len(a.encode()))
target=p();err=s()
assert not fun('GetTargetFromTriple',i,s,p,p)(triple,byref(target),byref(err))
mach=fun('CreateTargetMachine',p,p,s,s,s,i,i,i)(target,triple,b'generic',b'',2,0,0)
assert not fun('TargetMachineEmitToFile',i,p,p,s,i,p)(mach,mod,b'code.obj',1,byref(err)),err.value
libs=[]
for lib,syms in [('KERNEL32','GetProcessHeap HeapAlloc HeapFree'),('GDI32','CreateDIBSection DeleteObject'),('OLE32','CoCreateInstance'),('SHLWAPI','SHCreateMemStream'),('WindowsCodecs','WICConvertBitmapSource')]:
 Path('import.def').write_text('LIBRARY '+lib+'.dll\nEXPORTS\n'+'\n'.join(syms.split())+'\n')
 Path('exports.s').write_text('.text\n'+''.join('.globl '+n+'\n'+n+': ret\n' for n in syms.split()))
 run('as','exports.s','-o','exports.o')
 run('objcopy','-O','pe-x86-64','exports.o','exports.obj')
 run('ld','-mi386pep','--dll','--out-implib',lib+'.a','-o','dummy.dll','import.def','exports.obj')
 libs.append(lib+'.a')
run('ld','-mi386pep','--dll','--dynamicbase','--nxcompat','--high-entropy-va','--no-insert-timestamp','--entry','0','--image-base','0x180000000','-s','-o','LivpThumb02.dll','code.obj',str(here / 'exports.def'),*libs)
digest = hashlib.sha256(Path('LivpThumb02.dll').read_bytes()).hexdigest()
print('SHA-256', digest)
dest.parent.mkdir(parents=True, exist_ok=True)
shutil.copyfile('LivpThumb02.dll', dest)
os.chdir(here)
temp.cleanup()
print('Built', dest)
