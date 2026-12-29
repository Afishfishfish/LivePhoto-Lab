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
            var group=new Album();
            group.Paths.Add(group.Key+"000000.MP.jpg");
            group.Paths.Add(group.Key+"000002.MP.jpg");
            Require(group.IndexInTitle("Photos - "+group.Paths[1])==1,"resolve current preview with gaps");
            Require(group.IndexInTitle(group.Key+"000000.MP")==0,"hidden jpg extension");
            Require(group.IndexInTitle("unrelated.MP.jpg")==-1,"ignore unrelated photos");
            var s=new ArrowStep();
            Require(s.Step(0,1,3,false,false,false)==-1,"wait for press");
            Require(s.Step(20,1,3,false,true,false)==-1,"native navigation gets priority");
            Require(s.Step(419,1,3,false,false,false)==-1,"defer for 400 ms");
            Require(s.Step(420,1,3,false,false,false)==2,"right moves to third photo");
            s.Step(450,2,3,false,false,false);s.Step(470,2,3,true,false,false);
            Require(s.Step(900,1,3,false,false,false)==-1,"no second move after native change");
            s.Step(950,1,3,true,false,false);
            Require(s.Step(1400,1,3,true,false,false)==0,"left moves to first photo");
            Require(s.Step(2000,1,3,true,false,false)==-1,"no auto-repeat");
            s.Step(2100,0,3,false,false,false);s.Step(2120,0,3,true,false,false);
            Require(s.Step(2530,0,3,false,false,false)==-1,"stop at first");
            s.Step(2600,1,3,false,false,false);s.Step(2620,1,3,false,true,false);
            s.Reset();
            Require(s.Step(3070,1,3,false,false,false)==-1,"cancel after focus loss");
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
