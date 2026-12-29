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
                Require(files.Count==3&&files[1]==name,"stable folder order without recursion");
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
            group.Paths.Add(group.Key+"000000.MP.jpg");
            group.Paths.Add(group.Key+"000002.MP.jpg");
            Require(group.IndexInTitle("Photos - "+group.Paths[1])==1,"resolve current preview with gaps");
            Require(group.IndexInTitle(group.Key+"000000.MP")==0,"hidden jpg extension");
            Require(group.IndexInTitle("unrelated.MP.jpg")==-1,"ignore unrelated photos");
        }

        [STAThread]
        public static int Main() {
            try {
                Navigation();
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
