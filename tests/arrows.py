"""Portable state-machine exercise. Compile the C#/C++ common subset, no Win32 or CLR."""
from pathlib import Path
import subprocess, tempfile

src=(Path(__file__).resolve().parents[1]/'Source/Album.cs').read_text(encoding='utf-8-sig')
body=src.split("internal sealed class ArrowStep {",1)[1].split("\n}",1)[0]
body=body.replace("internal ","")
code="#include <cassert>\nstatic_assert(sizeof(long)==8);\nstruct Stepper {"+body+"\n};\n"+r'''
int main(){
    for(int n=1;n<=12;++n)for(int i=0;i<n;++i)for(int d:{-1,1}){
        Stepper s;
        int dest=(i+d<0||i+d>=n)?-1:i+d;
        assert(s.Step(0,i,n,false,false,false)==-1);
        assert(s.Step(20,i,n,d<0,d>0,false)==-1);
        assert(s.Step(419,i,n,false,false,false)==-1);
        assert(s.Step(420,i,n,false,false,false)==dest);
        assert(s.Step(600,i,n,false,false,false)==-1);
        assert(s.Step(610,i,n,d<0,d>0,false)==-1);
        assert(s.Step(1100,i,n,d<0,d>0,false)==dest);
        assert(s.Step(1200,i,n,d<0,d>0,false)==-1);
        assert(s.Step(1800,i,n,d<0,d>0,false)==-1);
        for(int reason=0;reason<6;reason++){
            s.Reset();
            s.Step(0,i,n,false,false,false);
            s.Step(10,i,n,d<0,d>0,false);
            switch(reason){
                case 0:s.Reset();break;
                case 1:s.Step(30,i,n,false,false,true);break;
                case 2:s.Step(90,i,n,true,true,false);break;
                case 3:s.Step(300,dest,n,false,false,false);break;
                case 4:s.Step(250,-1,n,false,false,false);break;
                case 5:s.Step(200,i,n,d>0,d<0,false);break;
            }
            assert(s.Step(450,i,n,false,false,false)==-1);
        }
    }
}
'''
with tempfile.TemporaryDirectory() as tmp:
    binary=Path(tmp)/'nav'
    subprocess.run(['g++','-std=c++17','-Wall','-Werror','-include','initializer_list','-x','c++','-','-o',binary],
                   input=code,text=True,check=True)
    subprocess.run([binary],check=True)
print("PASS arrow state: 156 page/position/direction cases, timing, held keys and six cancellations each")
