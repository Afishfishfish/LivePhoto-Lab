using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace LivePhotoLab {
    // Compile against the unchanged release sources. Do not open Photos or create a mount.
    internal static class Tests {
        static void Require(bool ok, string text) {
            if (!ok) throw new Exception(text);
            Console.WriteLine("PASS " + text);
        }

        static void Reject(byte[] bytes, string label) {
            try {
                using (var stream = new MemoryStream(bytes, false)) Photo.Read(stream, false);
            } catch (InvalidDataException) {
                Console.WriteLine("PASS " + label);
                return;
            }
            throw new Exception("Accepted invalid input: " + label);
        }

        static Motion.Picture Wrap(Photo source) {
            var method = typeof(Motion).GetMethod("Original", BindingFlags.NonPublic | BindingFlags.Static);
            return (Motion.Picture)method.Invoke(null, new object[]{source});
        }

        static void RoundTrip(Photo src, string expected, string name) {
            byte[] video = (byte[])src.Movie.Clone();
            var picture = Wrap(src);
            Require(picture.Hash == expected, name + " golden digest");
            Require(Convert.ToBase64String(video) == Convert.ToBase64String(picture.Movie),
                    name + " unchanged video");
            Require(Encoding.ASCII.GetString(picture.Still).Contains("MicroVideoOffset=\"" + video.Length + "\""),
                    name + " XMP offset");
            src.Still = picture.Still;
            Require(Wrap(src).Hash == expected, name + " replace old XMP without duplication");
        }

        static byte[] Archive(int count, byte[] jpg) {
            using (var data = new MemoryStream()) {
                using (var z = new ZipArchive(data, ZipArchiveMode.Create, true)) {
                    for (int i=0; i<count; i++) {
                        string name = i==0 ? "visible.JPG" : "__MACOSX/" + i + ".jpg";
                        using (var f = z.CreateEntry(name).Open()) {
                            f.Write(jpg, 0, jpg.Length);
                            if (i>0) f.WriteByte(0);
                        }
                    }
                }
                return data.ToArray();
            }
        }

        static void FileOperations() {
            string root=Path.Combine(Path.GetTempPath(),"livp-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try {
                string name=Path.Combine(root,"02 静物.livp");
                File.Copy(@"examples\LIVE-H264.livp",name);
                var source=Photo.Load(name);
                File.WriteAllText(Path.Combine(root,"02 静物.mov"),"existing");
                Extract.Save(source,name,root,true,true);
                string pair=Path.Combine(root,"02 静物 (1)");
                Require(File.ReadAllText(Path.Combine(root,"02 静物.mov"))=="existing","preserve existing file");
                Require(Convert.ToBase64String(File.ReadAllBytes(pair+".mov"))==Convert.ToBase64String(source.Movie),"exact original video");
                Require(Convert.ToBase64String(File.ReadAllBytes(pair+".jpg"))==Convert.ToBase64String(source.Still),"exact original photo");
                Extract.Save(source,name,root,true,false);
                Require(File.Exists(Path.ChangeExtension(name,".jpg")),"still-only extraction");
                Extract.Save(source,name,root,false,true);
                Require(File.Exists(Path.Combine(root,"02 静物 (2).mov")),"movie-only extraction");
                File.Copy(name,Path.Combine(root,"01.LIVP"));
                File.Copy(name,Path.Combine(root,"03.livp"));
                Directory.CreateDirectory(Path.Combine(root,"other"));
                File.Copy(name,Path.Combine(root,@"other\04.livp"));
                var files=Album.Files(name);
                Require(files.Count==5&&files.Contains(name)&&files.Contains(pair+".jpg")&&
                    files.Contains(Path.ChangeExtension(name,".jpg")),"include same-stem JPEG and LIVP without recursion");
                string sub=Path.Combine(root,"mixed");
                Directory.CreateDirectory(sub);
                string a=Path.Combine(sub,"IMG_2.JPG"),b=Path.Combine(sub,"IMG_3.livp"),c=Path.Combine(sub,"IMG_10.heic");
                File.Copy(name,b);
                File.WriteAllBytes(a,source.Still);
                File.Copy(@"examples\LIVE.heic",c);
                File.WriteAllText(Path.Combine(sub,"IMG_4.aae"),"sidecar");
                File.WriteAllText(Path.Combine(sub,"IMG_5.mov"),"movie");
                string hidden=Path.Combine(sub,"IMG_6.png");
                File.WriteAllBytes(hidden,source.Still);
                File.SetAttributes(hidden,FileAttributes.Hidden);
                foreach(string start in new[]{a,b,c}){
                    var list=Album.Files(start);
                    Require(list.Count==3&&list[0]==a&&list[1]==b&&list[2]==c,"numeric name order, selected item and filters");
                }
                foreach(string path in new[]{a,c}){
                    var preview=Motion.ReadPreview(path);
                    Require(preview.Movie.Length==0&&Convert.ToBase64String(preview.Still)==
                        Convert.ToBase64String(File.ReadAllBytes(path)),"exact ordinary bytes, no attached movie");
                }
                Require(Motion.ReadPreview(b).Movie.Length==source.Movie.Length,"motion still attached");
                File.WriteAllText(Path.Combine(sub,"broken.jpg"),"incorrect photo data");
                bool rejected=false;
                try{Motion.ReadPreview(Path.Combine(sub,"broken.jpg"));}catch(InvalidDataException){rejected=true;}
                Require(rejected,"skip mislabeled JPEG");
                var mixed=new Album();
                var items=Album.Files(b);
                int pos=items.IndexOf(b);
                var anchor=Motion.ReadPreview(b);
                var page=mixed.Prepare(items,pos,anchor,0);
                Require(mixed.Skipped==1&&page.Count==3&&page[pos]==anchor&&
                    page[items.IndexOf(a)].Movie.Length==0&&page[items.IndexOf(c)].Movie.Length==0,
                    "mixed page retains anchor and skips broken neighbor");
                Require(Motion.ReadPreview(c,12)==null,"defer intact still beyond remaining budget");
                var pages=new System.Collections.Generic.List<string>();
                for(int i=0;i<13;i++)pages.Add(i==0?b:(i==12?c:a));
                var firstPage=new Album();
                Require(firstPage.Prepare(pages,0,anchor,1).Count==12&&firstPage.Next==c,"page starts at a still on next click");
                var nextPage=new Album();
                Require(nextPage.Prepare(pages,12,Motion.ReadPreview(c),1).Count==1&&
                    nextPage.Previous==a&&nextPage.Next==null,"last group with one still");
                Require(ThumbnailSetup.Payload().Length==10752,"verified thumbnail payload");
                Require(Motion.CheckSample().Length>0,"offline setup self-test");
            } finally { Directory.Delete(root,true); }
        }

        static void Navigation(){
            Require(Motion.UseAlbum("",true,true),"double click local photo");
            Require(!Motion.UseAlbum("",false,true)&&!Motion.UseAlbum("",true,false),"single fallback");
            foreach(string option in new[]{"--manual","--open","--single","--extract"})
                Require(!Motion.UseAlbum(option,true,true),"single route "+option);
            foreach(string option in new[]{"--folder","--browse","--browse-prev","--browse-next"})
                Require(Motion.UseAlbum(option,false,false),"explicit route "+option);
            foreach(string option in new[]{"","--quiet","--quiet-prev","--quiet-next"})
                Require(Motion.UseAlbum(option,true,true)&&Motion.QuietRoute(option),"private Shell route "+option);
            foreach(string option in new[]{"--browse","--browse-prev","--browse-next","--folder"})
                Require(!Motion.QuietRoute(option),"explicit Explorer route "+option);
            var expected=new System.Collections.Generic.List<string>{@"X:\View\01.jpg",@"X:\View\02.MP.jpg",@"X:\View\03.heic"};
            string target=expected[1];
            Require(QuietAlbum.FindStart(expected,target,new[]{target,expected[2],expected[0]})==0,"Shell order may differ");
            Require(QuietAlbum.FindStart(expected,target,new[]{expected[0],target})==-1,"wait for whole group");
            Require(QuietAlbum.FindStart(expected,target,new[]{target,target,expected[0]})==-1,"reject duplicate");
            Require(QuietAlbum.FindStart(expected,target,new[]{@"X:\Other\01.jpg",target,expected[2]})==-1,"reject unrelated folder");
            Require(QuietAlbum.FindStart(expected,"outside.jpg",expected.ToArray())==-1,"refuse wrong selection");
            for(int n=1;n<=300;n++)for(int pos=0;pos<n;pos++)for(int d=-1;d<=1;d++){
                int start=Album.StartIndex(pos,n,d),end=Album.EndIndex(pos,n,d,start);
                if(start<0||end>n||start>pos||end<=pos||end-start>Album.PageSize||
                    (d>0&&start!=pos)||(d<0&&end!=pos+1)||
                    (d==0&&((pos>0&&pos==start)||(pos<n-1&&pos==end-1))))
                    throw new Exception("bad album boundary");
            }
            Require(true,"album bounds through 300 items");
            var first=new ExplorerAlbum.Once();
            Require(first.Waiting&&first.Claim()&&!first.Claim()&&first.Finish(),"one activation for a group");
            var expired=new ExplorerAlbum.Once();
            Require(!expired.Finish()&&!expired.Claim(),"no late open after timeout");
            var failed=new ExplorerAlbum.Once();
            failed.Claim();failed.Failed();
            Require(!failed.Finish()&&!failed.Claim(),"no retry on uncertain activation");
            var group=new Album();
            foreach(string ext in new[]{"jpg","jpeg","jpe","heic","heif","avif","tif","tiff","png","bmp","gif","webp"})
                Require(Album.IsStill("A."+ext)&&!Album.IsLivp("A."+ext),"allow "+ext);
            Require(!Album.IsStill("X.livp")&&!Album.IsStill("X.jpg.exe"),"extension boundary");
            group.Paths.Add(group.PreviewName("2025.12.18 相册.livp",0,@"X:\Ram"));
            group.Paths.Add(group.PreviewName("2025.12.18 相册.jpg",1,@"X:\Ram"));
            group.Paths.Add(group.PreviewName("New.heic",2,@"X:\Ram"));
            Require(group.Paths[0].EndsWith(".MP.jpg")&&group.Paths[1].EndsWith(".jpg")&&
                group.Paths[2].EndsWith(".heic")&&group.Paths[1].Contains("2025.12.18 相册"),"keep name and type");
            for(int i=0;i<group.Paths.Count;i++){
                Require(group.IndexInTitle("Photos - "+group.Paths[i])==i,"resolve current preview");
                Require(group.IndexInTitle(Path.GetFileNameWithoutExtension(group.Paths[i]))==i,"hidden extension");
            }
            Require(group.IndexInTitle(new Album().PreviewName("New.heic",2,@"X:\Ram"))==-1,"different session");
            string folder=@"X:\Ram";
            string longName=group.PreviewName(new String('A',230)+".heic",4,folder);
            Require(Path.Combine(folder,longName).Length<=248&&longName.EndsWith(".heic"),"long path budget");
            Require(group.IndexInTitle("unrelated.MP.jpg")==-1,"ignore unrelated photos");
        }

        [STAThread]
        public static int Main() {
            try {
                Navigation();
                const string uninstall=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LivePhotoLab.Photos20";
                Require(Install.IsRc1(2,1,0,10)&&!Install.IsRc1(2,1,0,11)&&!Install.IsRc1(2,0,0,6),"RC1 build gate");
                Require(Install.RcField(uninstall,"DisplayVersion")=="2.1.0-rc.1"&&
                        Install.RcField(uninstall,"DisplayName")==null&&
                        Install.RcField(uninstall+"2","DisplayVersion")==null,"RC1 field allowlist");
                var large=new Album();
                for(int i=0;i<2000;i++)large.Paths.Add(large.PreviewName("样片.livp",i,@"C:\Album"));
                var reversed=large.Paths.ToArray();
                Array.Reverse(reversed);
                Require(QuietAlbum.FindStart(large.Paths,large.Paths[12],reversed)==1987,"2000-item selection");
                reversed[0]=reversed[1];
                Require(QuietAlbum.FindStart(large.Paths,large.Paths[12],reversed)<0,"duplicate entry rejected");
                var pic=Motion.CheckSample();
                var sample=new Snapshot{Sample=pic,Size=pic.Length};
                var cache=new AlbumCache(1024*1024);
                IntPtr dst=System.Runtime.InteropServices.Marshal.AllocHGlobal(2);
                try{
                    Require(cache.Copy(sample,(ulong)pic.Length,2,dst)==0,"stream EOF");
                    Require(cache.Copy(sample,(ulong)pic.Length-1,2,dst)==1,"stream final byte");
                    Require(cache.Copy(sample,(ulong)pic.Still.Length-1,2,dst)==2&&
                        System.Runtime.InteropServices.Marshal.ReadByte(dst,0)==pic.Still[pic.Still.Length-1]&&
                        System.Runtime.InteropServices.Marshal.ReadByte(dst,1)==pic.Movie[0],"cover/movie boundary");
                    var first=Snapshot.Scan(Path.GetFullPath(@"examples\LIVE-H264.livp"));
                    var second=Snapshot.Scan(Path.GetFullPath(@"Source\Sample.livp"));
                    var lru=new AlbumCache(Math.Max(first.Size,second.Size));
                    Require(lru.Copy(first,0,2,dst)==2&&lru.Copy(second,0,2,dst)==2&&lru.Count==1,"LRU eviction");
                    Require(lru.Copy(first,0,2,dst)==2&&lru.Loads==3,"evicted item reload");
                    Require(cache.Copy(sample,0,2,dst)==2&&System.Runtime.InteropServices.Marshal.ReadByte(dst,0)==255,"reverse read");
                }finally{System.Runtime.InteropServices.Marshal.FreeHGlobal(dst);}
                const string tag="/Afishfishfish/LivePhoto-Lab/releases/tag/v2.2.0";
                Require(ReleaseCheck.VersionFromLocation(tag)==new Version(2,2,0),"stable release");
                Require(ReleaseCheck.VersionFromLocation(tag+"-rc.1")==null&&
                    ReleaseCheck.VersionFromLocation("https://example.org"+tag)==null,"ignore prereleases and other hosts");
                FileOperations();
                Photo hevc;
                using (var data = Assembly.GetExecutingAssembly().GetManifestResourceStream("Test.livp"))
                using (var bytes = new MemoryStream()) {
                    data.CopyTo(bytes);
                    bytes.Position = 0;
                    hevc = Photo.Read(bytes, false);
                }
                var jpg = hevc.Still;
                RoundTrip(hevc, "2655a04c2df64c2f2ca8146b95d6a7777de588a71ef23da1f1dc14614f62ec78", "HEVC");
                RoundTrip(Photo.Load(@"examples\LIVE-H264.livp"),
                    "c4235f4ec5d4f84c3279f5031015b36e7e95aba639ae2cfd8cfe1dec42b47918", "H264");
                Reject(new byte[8], "short file");
                Reject(new byte[256], "missing ZIP directory");
                Reject(Archive(129, jpg), "too many entries");
                using (var bytes = new MemoryStream(Archive(2, jpg))) {
                    var single = Photo.Read(bytes, false);
                    Require(single.Still.Length == jpg.Length && single.Movie == null, "ignore hidden files");
                }
                using (var file = File.OpenRead(@"examples\LIVE-H264.livp")) {
                    var cover = Photo.Read(file, true);
                    Require(cover.Still.Length == jpg.Length && cover.Movie == null, "cover-only read");
                }
                return 0;
            } catch (Exception ex) {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
