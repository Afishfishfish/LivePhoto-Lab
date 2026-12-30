"""Portable checks for the release fixtures. The production C# path is tested by Tests.cs."""
import hashlib
import io
import re
import struct
import unittest
import zipfile
from pathlib import Path
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Source"
CASES = {
    "examples/LIVE-H264.livp": "c4235f4ec5d4f84c3279f5031015b36e7e95aba639ae2cfd8cfe1dec42b47918",
    "Source/Sample.livp": "2655a04c2df64c2f2ca8146b95d6a7777de588a71ef23da1f1dc14614f62ec78",
}
XMP = b"http://ns.adobe.com/xap/1.0/\0"


def fixture(path):
    with zipfile.ZipFile(ROOT / path) as z:
        if set(z.namelist()) != {"Live.jpg", "Live.mov"}:
            raise ValueError("Unexpected sample members")
        return z.read("Live.jpg"), z.read("Live.mov")


def reference(jpg, mov):
    # Both generated JPEG samples have a single JFIF APP0. This is a test oracle only.
    if not jpg.startswith(b"\xff\xd8\xff\xe0") or not jpg.endswith(b"\xff\xd9"):
        raise ValueError("Not a supported test JPEG")
    at = 4 + int.from_bytes(jpg[4:6], "big")
    if mov[4:12] != b"ftypqt  ":
        raise ValueError("Expected QuickTime")
    xml = (SRC / "Mode4.xml").read_bytes().replace(b"@MIME@", b"video/quicktime")
    xml = xml.replace(b"@SIZE@", str(len(mov)).encode("ascii"))
    seg = XMP + xml
    return jpg[:at] + b"\xff\xe1" + struct.pack(">H", len(seg)+2) + seg + jpg[at:] + mov


class Checks(unittest.TestCase):
    def test_golden(self):
        for path, expected in CASES.items():
            with self.subTest(path=path):
                jpg, mov = fixture(path)
                photo = reference(jpg, mov)
                self.assertEqual(hashlib.sha256(photo).hexdigest(), expected)
                pos = photo.index(XMP)
                n = int.from_bytes(photo[pos-2:pos], "big") - 2
                meta = ET.fromstring(photo[pos+len(XMP):pos+n])
                camera = "{http://ns.google.com/photos/1.0/camera/}"
                item = "{http://ns.google.com/photos/1.0/container/item/}"
                legacy = int(next(e.attrib[camera+"MicroVideoOffset"] for e in meta.iter()
                                  if camera+"MicroVideoOffset" in e.attrib))
                modern = int(next(e.attrib[item+"Length"] for e in meta.iter()
                                  if e.get(item+"Semantic") == "MotionPhoto"))
                self.assertEqual((legacy, modern), (len(mov), len(mov)))
                self.assertEqual(photo[-modern:], mov)
                self.assertEqual(photo[-modern-2:-modern], b"\xff\xd9")

    def test_preflight_reference(self):
        self.assertIn(CASES["Source/Sample.livp"], (SRC / "Motion.cs").read_text("utf-8-sig"))

    def test_preflight_status(self):
        ram=(SRC/"RamSession.cs").read_text("utf-8-sig")
        app=(SRC/"Motion.cs").read_text("utf-8-sig")
        self.assertIn('session.Probe("预检",true,out passed)',app)
        self.assertIn('if(!passed)throw new IOException(status)',app)
        self.assertNotIn('status.EndsWith(',app)
        self.assertLess(ram.index("passed=false;"),ram.index("passed=!pixels;"))
        self.assertLess(ram.index("pic.CopyPixels("),ram.index("passed=true;"))

    def test_compilers(self):
        for script in [*ROOT.glob("*.cmd"), ROOT / "tools/build.cmd"]:
            text = script.read_text("ascii")
            for line in (s for s in text.splitlines() if "/target:" in s):
                for entry in SRC.iterdir():
                    self.assertIn("Source\\" + entry.name, line)
                self.assertIn("Sample.livp,Test.livp", line)
                self.assertIn("Mode4.xml,Mode4.xml", line)
                self.assertIn("/platform:x64", line)

    def test_optional_native_component(self):
        digest=hashlib.sha256((ROOT/"extras/thumbnail/LivpThumb02.dll").read_bytes()).hexdigest().upper()
        self.assertEqual(digest,"7B7E6D33CD4CACA521B7422FF453D0E850AF05A6A26B99A8D9B1D41613F24052")
        self.assertIn(digest,(SRC/"ThumbnailSetup.cs").read_text("utf-8-sig"))
        for script in [*ROOT.glob("*.cmd"), ROOT/"tools/build.cmd"]:
            self.assertIn(r"/resource:extras\thumbnail\LivpThumb02.dll,Lab.Native",script.read_text("ascii"))

    def test_entry_points(self):
        setup=(SRC/"Install.cs").read_text("utf-8-sig")
        app=(SRC/"Motion.cs").read_text("utf-8-sig")
        for flag in ("--browse","--extract","--remove"):
            self.assertIn(flag,setup)
            self.assertIn(flag,app)
        self.assertIn("Photos20",setup)
        self.assertNotIn("Photos16",setup)
        for label in ("Remove-AppxPackage","Remove-AppxProvisionedPackage","ms-photos:viewer"):
            self.assertNotIn(label,"".join(p.read_text("utf-8-sig") for p in SRC.glob("*.cs")))

    def test_rc_routes(self):
        motion=(SRC/"Motion.cs").read_text("utf-8-sig")
        setup=(SRC/"Install.cs").read_text("utf-8-sig")
        view=(SRC/"ExplorerAlbum.cs").read_text("utf-8-sig")
        self.assertIn('action==""&&local&&defaultPhotos',motion)
        self.assertIn('new Field(Menu+@"\\command","",SingleCommand)',setup)
        self.assertIn('ChangeMenu(false)',setup)
        for flag in ('--single','--browse','--folder','--browse-next','--browse-prev'):
            self.assertIn(flag,motion)
        for guard in ('before.Contains(folder)','tabs.Count!=1','pid!=folderPid','GetForegroundWindow()==photos'):
            self.assertIn(guard,view)
        self.assertEqual(view.count('ShowWindowAsync(folder,7)'),1)
        for dangerous in ('WM_CLOSE','SendMessage(','PostMessage(','CloseMainWindow','SendKeys'):
            self.assertNotIn(dangerous,view)

    def test_mixed_album(self):
        album=(SRC/"Album.cs").read_text("utf-8-sig")
        motion=(SRC/"Motion.cs").read_text("utf-8-sig")
        view=(SRC/"ExplorerAlbum.cs").read_text("utf-8-sig")
        stills=set(re.findall(r'case "(\.\w+)":',album))
        self.assertEqual(stills, set(re.findall(r'case "(\.\w+)":',motion)))
        self.assertEqual(stills|{'.livp'},set(re.findall(r'\*(\.\w+)',album)))
        self.assertTrue({'.jpg','.png','.heic','.webp'}<=stills)
        self.assertNotIn('"*.livp"',album)
        self.assertIn('files.Sort(CompareNames)',album)
        self.assertIn('Motion.ReadPreview(all[i],Budget-used)',album)
        self.assertIn('return Pair(raw,new byte[0]);',motion)
        self.assertIn('browse&&Album.IsStill(file)',motion)
        self.assertIn('PhotoShell.IsDefault(Path.GetExtension(path))',view)
        self.assertEqual((ROOT/'examples/LIVE.heic').read_bytes()[4:12],b'ftypheic')

    def test_private_shell_view(self):
        private=(SRC/"QuietAlbum.cs").read_text("utf-8-sig")
        app=(SRC/"Motion.cs").read_text("utf-8-sig")
        group=(SRC/"Album.cs").read_text("utf-8-sig")
        self.assertIn('if(quiet)background.Open(album);',app)
        self.assertIn('else if(!ExplorerAlbum.Open(album,selectOnly))',app)
        self.assertEqual(private.count('view.InvokeVerbOnSelection("open")'),1)
        for verb in ('SHOpenFolderAndSelectItems','Process.Start','owner.Show','ShowWindow','SendKeys','PhotoShell.Open','ExplorerAlbum.Open'):
            self.assertNotIn(verb,private)
        for guard in ('total==1','FilePath(chosen)','pending.Remove','PhotoShell.IsDefault','browser.Destroy()'):
            self.assertIn(guard,private)
        for option in ('--quiet-prev','--quiet-next','--browse-prev','--browse-next'):
            self.assertIn(option,app)
            self.assertIn(option,group)
        self.assertIn('rc==24?"--quiet":rc==25?"--folder":"--browse"',app)

    def test_shell_com_layout(self):
        private=(SRC/"QuietAlbum.cs").read_text("utf-8-sig")
        # Offsets from shobjidl_core.h including IUnknown at 0..2.
        slots={'IBrowser':{'Initialize':3,'Destroy':4,'SetOptions':11,'BrowseToIDList':13,'GetCurrentView':17},
               'IView':{'ItemCount':7,'SelectItem':15,'GetItem':29,'GetSelection':32,'InvokeVerbOnSelection':34},
               'IItem':{'GetDisplayName':5},'ISelection':{'GetCount':7,'GetItemAt':8}}
        for interface,layout in slots.items():
            body=private.split('interface '+interface+' {',1)[1].split('}',1)[0]
            methods=re.findall(r'(?:int|void)\s+(\w+)\(',body)
            for name,slot in layout.items():
                self.assertEqual(3+methods.index(name),slot,name)

    def test_native_album(self):
        view=(SRC/"ExplorerAlbum.cs").read_text("utf-8-sig")
        watch=(SRC/"Watch.cs").read_text("utf-8-sig")
        album=(SRC/"Album.cs").read_text("utf-8-sig")
        motion=(SRC/"Motion.cs").read_text("utf-8-sig")
        self.assertIn("else if(!Launch(path,route))",motion)
        self.assertEqual(motion.count("ExplorerAlbum.Open("),1)
        self.assertNotIn("PhotoShell.Open(file,PhotoShell.Preferred())",album)
        self.assertNotIn("PhotoShell.Open(",watch[watch.index("    void Tick()"):])
        for feature in ("GetAsyncKeyState","SetForegroundWindow","SendKeys","RegisterHotKey","ArrowStep"):
            self.assertNotIn(feature,watch+album+view)
        self.assertEqual(view.count('((InvokePattern)inv).Invoke()'),1)
        self.assertIn('if(selectOnly)return true;',view)
        self.assertIn('if(!gate.Claim())return;',view)
        self.assertIn('hwnd!=GetForegroundWindow()',view)
        self.assertIn('chosen.Length!=1',view)
        for script in [*ROOT.glob("*.cmd"), ROOT/"tools/build.cmd"]:
            for line in script.read_text("ascii").splitlines():
                if "/target:" in line:
                    for key in ("UIAutomationClient.dll","UIAutomationTypes.dll"):
                        self.assertIn("/r:"+key,line)

    def test_stable_upgrade(self):
        setup=(SRC/"Install.cs").read_text("utf-8-sig")
        motion=(SRC/"Motion.cs").read_text("utf-8-sig")
        dashboard=(SRC/"Dashboard.cs").read_text("utf-8-sig")
        self.assertIn('AssemblyInformationalVersion("2.1.0")',motion)
        for attr in ('FileVersion','Version'):
            version=re.search(r'Assembly'+attr+r'\("([0-9.]+)"\)',motion)[1]
            self.assertEqual(tuple(map(int,version.split('.'))),(2,1,0,11))
        self.assertIn('version.FilePrivatePart==11',dashboard)
        self.assertIn('new Field(Uninst,"DisplayVersion","2.1.0")',setup)
        self.assertIn('Same(proc.MainModule.FileName,Exe)',setup)
        self.assertNotIn('.Kill()',setup)
        self.assertIn('File.Replace(backup,Exe,null)',setup)
        apply=setup[setup.index('    static void Apply()'):]
        self.assertLess(apply.index('RequireIdle();'),apply.index('Update(previous,next)'))
        self.assertIn('RequireIdle();',apply[apply.index('static int Remove()'):])

        for guard in ('(legacy||rc1)&&Object.Equals(data,PriorValue(existing,rc1))','VerifyFields(records);',
                      'Swap(swapped[i],false,rc1)','const string Id="LivePhotoLab.Photos.20"',
                      'const string FileName="LivePhotoLab2.exe"','oldApp.Undo()','if(removed)oldApp.Add()'):
            self.assertIn(guard,setup)
        update=setup[setup.index('static void Update('):setup.index('static bool BetaMenu()')]
        self.assertLess(update.index('VerifyInstalledProgram();'),update.index('File.Delete(backup)'))
        self.assertIn('arg=="--verify-installed"',motion)

    def test_rc1_to_stable(self):
        setup=(SRC/"Install.cs").read_text()
        self.assertIn('major==2&&minor==1&&build==0&&revision==10',setup)
        self.assertIn('path==Uninst&&key=="DisplayVersion"?"2.1.0-rc.1":null',setup)
        self.assertIn('if(rc1)return RcField(f.Path,f.Key);',setup)
        self.assertIn('Swap(v,true,rc1);',setup)
        self.assertIn('string prior=RcField(field.Path,field.Key);',setup)
        self.assertIn('Drop(removal);',setup)
        self.assertIn('old=PriorValue(field,rc1)',setup)
        self.assertIn('CompareTo(new Version(2,1,0))>0',(SRC/"ReleaseCheck.cs").read_text())
        self.assertIn('升级到 2.1.0 正式版',(SRC/"Dashboard.cs").read_text())

    def test_distribution(self):
        for file in ('tools/setup/package.py','docs/RELEASE-v2.1.0.md','README.txt'):
            body=(ROOT/file).read_text()
            self.assertIn('LivePhotoLab-2.1.0-x64.exe',body)
            self.assertIn('LivePhoto-Lab-v2.1.0-Windows-x64.zip',body)
        motion=(SRC/'Motion.cs').read_text()
        self.assertLess(motion.index('Continuous.Show(file)'),motion.rindex('Picture image=ReadPreview(file)'))
        self.assertNotIn('ReleaseCheck.',motion)
        self.assertIn('if(opt.Checked)ReleaseCheck.Start(',(SRC/'Dashboard.cs').read_text())
        self.assertIn('req.AllowAutoRedirect=false',(SRC/'ReleaseCheck.cs').read_text())
        drive=(SRC/'ReadOnlyAlbum.cs').read_text()
        self.assertIn('VerifyStart(album.Selected,selected)',drive)
        self.assertIn('foreach(string file in Album.Files(selected))',drive)
        self.assertNotIn('PageSize',drive)
        self.assertIn('new AlbumCache(128*Photo.MB)',drive)

    def test_release_links(self):
        exe='LivePhotoLab-2.1.0-x64.exe'
        asset='LivePhoto-Lab-v2.1.0-Windows-x64.zip'
        for file in ('README.md','README.en.md','docs/RELEASE-v2.1.0.md'):
            body=(ROOT/file).read_text()
            self.assertIn(exe,body)
            self.assertIn(asset,body)
            self.assertNotIn('rc3-x64',body)
            if file.endswith('.md'):
                for link in re.findall(r'\]\(([^)]+)\)',body):
                    if '://' not in link and not link.startswith('#'):
                        self.assertTrue(((ROOT/file).parent/link).is_file(),link)

    def test_project_references(self):
        project = ET.parse(ROOT / "LivePhotoLab.csproj")
        includes = {e.attrib["Include"].replace("\\", "/") for e in project.iter()
                    if e.tag.endswith("}Compile")}
        self.assertEqual(includes, {str(p.relative_to(ROOT).as_posix()) for p in SRC.glob("*.cs")})


if __name__ == "__main__":
    unittest.main(verbosity=2)
