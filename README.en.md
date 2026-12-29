# LivePhoto Lab

[简体中文](README.md) · [MIT](LICENSE)

Open ZIP-based LIVP photos in Microsoft Photos on Windows 11 x64. The app builds a temporary Motion Photo JPEG on a WinFsp memory volume and opens it through the Windows file association. The source stays read-only. The original movie and its audio are passed through unchanged.

![Synthetic three-second demo](docs/media/live.webp)

## Quick start

1. Install Microsoft Photos and [WinFsp](https://winfsp.dev/rel/) with **Developer** selected for MEMFS. Check that your machine can decode the source media.
2. Extract the project ZIP. Run `01-Install.cmd` as your regular Windows user. It uses the local .NET Framework compiler and runs an in-memory sample check.
3. Set the **.livp** default to **LivePhoto Lab 1.6**. Leave JPEG associations unchanged.
4. Double-click [the H.264 sample](examples/LIVE-H264.livp) and try the motion control three times. The source of the clip is synthetic. Application dialogs are in Simplified Chinese.

The Photos window displays a temporary file. Save edits outside the mounted directory. The program does not intentionally persist a media copy, but Windows and Photos may use paging, history and caches. Windows HEIC decoding may be required. The original JPEG image data is reused where possible. Other supported stills are rendered to JPEG. The optional historical thumbnail source is in [extras/thumbnail](extras/thumbnail/README.md) and is not installed by the main app.

Run `02-Check.cmd` for diagnostics or `03-Uninstall.cmd` after closing previews. For a standalone build, run `tools\build.cmd test` or open [LivePhotoLab.csproj](LivePhotoLab.csproj) with the .NET Framework 4.8 targeting pack. Run `python tests/verify.py` for portable checks. Do not share private media or identifiable logs in issues.

[License](LICENSE) · [Dependencies](NOTICE.md) · [Privacy](SECURITY.md)
