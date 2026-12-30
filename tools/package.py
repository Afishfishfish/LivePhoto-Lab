"""Produce an allow-listed, source-based Windows distribution without installing it."""
import hashlib
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FILES = [
    "01-Install.cmd", "02-Check.cmd", "03-Uninstall.cmd", "README.txt",
    "LICENSE", "NOTICE.md", "Source/Install.cs", "Source/Live.ico",
    "Source/Livp.cs", "Source/Mode4.xml", "Source/Motion.cs",
    "Source/PhotoShell.cs", "Source/RamSession.cs", "Source/Sample.livp", "Source/Watch.cs",
    "tools/make-media.sh", "extras/thumbnail/LivpThumb02.dll",
    "Source/Album.cs", "Source/AlbumCache.cs", "Source/Continuous.cs", "Source/ReleaseCheck.cs", "Source/ReadOnlyAlbum.cs", "Source/ExplorerAlbum.cs", "Source/QuietAlbum.cs", "Source/Dashboard.cs", "Source/ThumbnailSetup.cs", "Source/Extract.cs",
]


def main():
    subprocess.run([sys.executable, str(ROOT / "tests/verify.py")], cwd=ROOT, check=True)
    dest = ROOT / "build" / "LivePhoto-Lab-CMD-v2.1.0-rc.1-x64.zip"
    dest.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(dest, "w") as z:
        for rel in sorted(FILES):
            src = ROOT / rel
            if src.is_symlink() or not src.resolve().is_relative_to(ROOT):
                raise ValueError(rel)
            data = src.read_bytes()
            if src.suffix in (".cs", ".cmd", ".txt"):
                data = data.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
            entry = zipfile.ZipInfo("LivePhoto-Lab-2.1.0-rc.1/" + rel, (2026, 12, 29, 0, 0, 0))
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            z.writestr(entry, data, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(dest) as z:
        if z.testzip() is not None or len(z.namelist()) != len(FILES):
            raise ValueError("Archive verification failed")
    digest = hashlib.sha256(dest.read_bytes()).hexdigest()
    dest.with_suffix(".zip.sha256").write_text(digest + "  " + dest.name + "\n", encoding="ascii")
    print(dest, digest)


if __name__ == "__main__":
    main()
