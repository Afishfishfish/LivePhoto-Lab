# LivePhoto Lab 2.0.0

**Double-click a .livp file to play a Live Photo in Microsoft Photos on Windows 11.** Browse nearby JPEG, PNG, HEIC and LIVP photos in one window using the arrow keys.

[Download for Windows x64](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip) · [简体中文](README.md) · [Changelog](CHANGELOG.md) · [MIT](LICENSE)

![Synthetic Live Photo with a white dot moving across a gradient](docs/media/live.webp)

The [sample](examples/LIVE-H264.livp) uses synthetic media. The installer and menus are in Simplified Chinese.

## Install or upgrade

1. Use Windows 11 x64 with Microsoft Photos. Install [WinFsp](https://winfsp.dev/rel/) with **Developer** selected for MEMFS x64. If MEMFS already works, keep your existing installation. HEIC and HEVC require system decoder support.
2. On the [Releases page](https://github.com/Afishfishfish/LivePhoto-Lab/releases), download **LivePhoto-Lab-v2.0.0-Windows-x64.zip** and check the SHA-256. Extract it and run **LivePhotoLab-2.0.0-x64.exe**. The unsigned launcher uses the local 64-bit .NET Framework compiler.
3. Select **无弹窗试用** to try the background album without changing file associations. Pick **Mixed/02.livp**. Press Left for 01.jpg, Right to return to 02, play the motion, then advance to 03.png and 04.heic. No extra Explorer window should appear.
4. Close previews, wait about 15 seconds and reopen the installer. Choose **安装 2.0** for a new install or **更新或修复 2.0** for a 2.0 beta or RC. The per-user installation at %LOCALAPPDATA%\LivePhotoLab\Photos20 can coexist with 1.6.
5. Set the **.livp** default app to **LivePhoto Lab 2.0**. Automatic group browsing requires Microsoft Photos as the JPEG default. The installer leaves ordinary photo associations unchanged.
6. Optional Explorer thumbnails require administrator approval. Choose **安装缩略图** to install the machine-wide handler. Existing handlers are preserved.

## Browse and extract

| Action | Behavior |
| --- | --- |
| Double-click a local LIVP | Open the selected preview from a private Shell view. Photos handles navigation |
| Right-click the tray icon | Find the current item, switch groups or release the current memory volume |
| Right-click a LIVP → Show more options → 仅播放这一张 · 2.0 | Open one file without reading neighbors |
| 连续浏览同目录实况 · 2.0 | Use the compatibility route through a visible Explorer window if arrows do not work |
| 提取原图和视频… | Save the original image, video or both to a chosen folder. Conflicts receive numbered names |

To start with an ordinary still, select it from the left trial button. Double-clicking the original still uses its usual app. If the selected extension has a different default, use **仅定位，由我双击** and choose Open with → Photos.

Groups use natural filename order, up to 12 files and a target of 128 MiB of published previews. A large selected Live Photo can open alone. Decoding and parallel sessions use additional memory. The tray menu starts another group in a separate session. The app does not recurse into subfolders. Automatic grouping skips network paths. Hidden, offline, system and reparse-point neighbors are excluded. Final navigation depends on Photos and its supported formats.

## Media and privacy

For a ZIP-based LIVP, the tool selects the largest eligible cover and movie, then packages a Motion Photo JPEG on a WinFsp memory volume. It reuses JPEG image data when possible, converts other supported covers for preview, and keeps the movie and audio bytes unchanged. Standalone stills retain their original bytes. Previews use a sequence number, a shortened source stem if necessary and a session marker. Originals stay read-only. No previews are saved beside them.

> [!IMPORTANT]
> Save edits outside the temporary volume. It is released about 12 seconds after the matching window disappears, after 3 minutes continuously hidden, or after 10 minutes without a match. Windows and Photos may retain history, paging data or caches.

- LIVP limits are 256 MiB, 128 archive entries, a 48 MiB JPEG, PNG, HEIC or HEIF cover and a 192 MiB MOV, MP4 or M4V video.
- Standalone JPEG, HEIC, HEIF, PNG, WebP, GIF, BMP, TIFF and AVIF files are limited to 128 MiB each. Actual playback and display depend on the system codecs and Photos version.

## Diagnostics, removal and development

Choose **自检** for diagnostics or **兼容试用** to test the Explorer route. Close previews and wait about 15 seconds before uninstalling from the panel or Windows Installed apps. Removing 2.0 leaves WinFsp and 1.6 installed.

Run **01-Install.cmd** from a source checkout, **02-Check.cmd** for a report and **03-Uninstall.cmd** to remove. On Windows, **tools\build.cmd test** compiles the app and runs offline C# tests. The [Visual Studio project](LivePhotoLab.csproj) targets .NET Framework 4.8. Run **python tests/verify.py** for portable checks.

[Development](docs/DEVELOPMENT.md) · [Architecture](docs/ARCHITECTURE.md) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Privacy](SECURITY.md)

LivePhoto Lab is independent of Microsoft and leaves the Photos installation intact. The project uses the [MIT license](LICENSE). See [NOTICE.md](NOTICE.md) for external dependencies.
