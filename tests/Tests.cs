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

        [STAThread]
        public static int Main() {
            try {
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
