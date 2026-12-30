> **Development branch · [2.1 RC1](docs/RELEASE-v2.1.0-rc.1.md)** includes on-demand browsing. Downloads and illustrations below refer to stable 2.0.0.

<p align="center"><a href="README.md">简体中文</a> &nbsp; · &nbsp; <strong>English</strong></p>

<img src="docs/media/banner-en.jpg" alt="LivePhoto Lab · Play LIVP files in Microsoft Photos" width="100%">

<p align="center">
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases/latest"><img src="https://img.shields.io/github/v/release/Afishfishfish/LivePhoto-Lab?color=087668" alt="Latest release"></a>
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/actions/workflows/ci.yml"><img src="https://github.com/Afishfishfish/LivePhoto-Lab/actions/workflows/ci.yml/badge.svg?branch=main" alt="Build and test"></a>
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases"><img src="https://img.shields.io/github/downloads/Afishfishfish/LivePhoto-Lab/total?color=2476ad" alt="Release downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-087668" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip"><img src="docs/media/download-en.png" width="302" alt="Download for Windows x64"></a>
</p>

**Double-click a `.livp` file and use the motion button in Microsoft Photos to play it.** Press ← or → to browse neighboring JPEG, LIVP, PNG and HEIC files in one window. The default mode keeps File Explorer in the background.

[v2.0.0 release notes](https://github.com/Afishfishfish/LivePhoto-Lab/releases/tag/v2.0.0) · [SHA-256](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip.sha256) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Report an issue](https://github.com/Afishfishfish/LivePhoto-Lab/issues/new?template=bug.yml)

LivePhoto Lab prepares previews on a WinFsp memory volume. It preserves the original video and audio without writing extra media files into your album.

![Mixed browsing illustration showing 01.jpg, a moving dot in 02.livp, 03.png and 04.heic](docs/media/mixed.gif)

*This illustration uses the Mixed album included in the download. The highlight tracks the selected file. The moving dot comes from the video inside 02.livp.*

## Try it on Windows 11

You need **Windows 11 x64**, **Microsoft Photos** and [WinFsp](https://winfsp.dev/rel/) with **Developer** selected. If the panel detects MEMFS x64, keep your existing installation. HEIC and HEVC require system decoder support. The installer and menus are in Simplified Chinese.

1. **Download** `LivePhoto-Lab-v2.0.0-Windows-x64.zip` from the [v2.0.0 release](https://github.com/Afishfishfish/LivePhoto-Lab/releases/tag/v2.0.0), check its [SHA-256](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip.sha256), then extract the whole archive. Run `LivePhotoLab-2.0.0-x64.exe`. The unsigned launcher uses the local 64-bit .NET Framework compiler.
2. **Try the sample.** Select **无弹窗试用** (try without opening Explorer), then open `Mixed/02.livp`. Play the moving dot, press ← for the JPEG and → to return to the LIVP. Continue right for PNG and HEIC. The trial leaves file associations unchanged.
3. **Install or upgrade.** Close the preview, wait about 15 seconds and reopen the installer. Select **安装 2.0** to install or **更新或修复 2.0** to upgrade a 2.0 beta or RC. You can keep 1.6 installed.
4. **Set defaults.** Select **默认应用设置** and choose **LivePhoto Lab 2.0** for `.livp`. For mixed browsing, check that **Microsoft Photos** opens `.jpg` by default. The installer preserves existing associations for regular photos.

![Illustrated guide to the trial, installation and default-app buttons in version 2.0.0](docs/media/setup-en.png)

For optional File Explorer thumbnails, select **安装缩略图** after installation. This machine-wide component needs administrator approval. Existing handlers are preserved.

## Everyday controls

| Task | Action |
| --- | --- |
| Move beyond the current group | Right-click the tray icon and choose the next or previous group. Each group holds up to 12 photos |
| Open one file | Right-click a LIVP → Show more options → 仅播放这一张 · 2.0 |
| Start with a still photo | Use 无弹窗试用 and select the still. Double-clicking a regular photo uses its usual app |
| Save the originals | Right-click a LIVP → Show more options → 提取原图和视频… and choose a folder. Name conflicts receive numbered filenames |
| Arrow keys do nothing | Check the JPEG default, then try 兼容试用. Compatibility mode opens a visible Explorer window |
| Only the still appears | Try `Mixed/02.livp` or the [H.264 sample](examples/LIVE-H264.livp). If it plays, check the codec of the original clip and your system decoders |

> [!IMPORTANT]
> **Save edits outside the temporary volume.** The app releases a group about 12 seconds after its Photos window disappears. Windows and Photos may retain history, paging data or caches.

<details>
<summary><strong>Why do I only see part of my folder?</strong></summary>

Groups use natural filename order, up to 12 files and a target of 128 MiB of published previews. A large selected Live Photo can open alone. Decoding and parallel sessions use additional memory. The tray menu starts another group in a separate session. The app does not recurse into subfolders. Automatic grouping skips network paths. Hidden, offline, system and reparse-point neighbors are excluded. Final navigation depends on Photos and its supported formats.

</details>

<details>
<summary><strong>Supported formats, file limits and memory management</strong></summary>

For a ZIP-based LIVP, the tool selects the largest eligible cover and movie, then packages a Motion Photo JPEG on a WinFsp memory volume. It reuses JPEG image data when possible, converts other supported covers for preview, and keeps the movie and audio bytes unchanged. Standalone stills retain their original bytes. Previews use a sequence number, a shortened source stem if necessary and a session marker. Originals stay read-only. No previews are saved beside them.

- LIVP limits are 256 MiB, 128 archive entries, a 48 MiB JPEG, PNG, HEIC or HEIF cover and a 192 MiB MOV, MP4 or M4V video.
- Standalone JPEG, HEIC, HEIF, PNG, WebP, GIF, BMP, TIFF and AVIF files are limited to 128 MiB each. Actual playback and display depend on the system codecs and Photos version.

The app also releases previews when the window stays hidden for three minutes or cannot be identified for ten minutes. To release a session manually, right-click its tray icon.

</details>

## Diagnostics, removal and development

The per-user installation lives in `%LOCALAPPDATA%\LivePhotoLab\Photos20`. Choose **自检** for diagnostics or **兼容试用** to test the Explorer route. Close previews and wait about 15 seconds before uninstalling from the panel or Windows Installed apps. Removing 2.0 leaves WinFsp and 1.6 installed.

Run **01-Install.cmd** from a source checkout, **02-Check.cmd** for a report and **03-Uninstall.cmd** to remove. On Windows, **tools\build.cmd test** compiles the app and runs offline C# tests. The [Visual Studio project](LivePhotoLab.csproj) targets .NET Framework 4.8. Run **python tests/verify.py** for portable checks.

[Development](docs/DEVELOPMENT.md) · [Architecture](docs/ARCHITECTURE.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Privacy](SECURITY.md)

LivePhoto Lab is independent of Microsoft and leaves the Photos installation intact. The project uses the [MIT license](LICENSE). See [NOTICE.md](NOTICE.md) for external dependencies.

[Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Artwork](docs/media/README.md)
