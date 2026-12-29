# LivePhoto Lab 2.0 RC 3

[简体中文](README.md) · [MIT](LICENSE)

Open ZIP-based LIVP photos in Microsoft Photos on Windows 11 x64. The app builds a temporary Motion Photo JPEG on a WinFsp memory volume and opens it through the Windows file association. The source stays read-only. The original movie and its audio are passed through unchanged.

![Synthetic three-second demo](docs/media/live.webp)

RC 3 mixes LIVP with nearby JPEG, HEIC, HEIF, PNG, WebP, GIF, BMP, TIFF and AVIF files in natural filename order. Ordinary pictures keep their bytes and extensions, up to 128 MiB each. System decoder support is required. Preview names include the original stem (shortened if needed), an index and a session token. Existing photo associations stay unchanged. To start on a still, select it using the trial button.

## Quick start

1. Install Microsoft Photos and [WinFsp](https://winfsp.dev/rel/) with **Developer** selected for MEMFS. Check that your machine can decode the source media.
2. Extract the Windows test ZIP and double-click LivePhotoLab-2.0-rc3-x64.exe. For a source checkout, run `01-Install.cmd` as your regular Windows user. It uses the local .NET Framework compiler and runs an in-memory sample check.
3. Set the **.livp** default to **LivePhoto Lab 2.0**. Leave JPEG associations unchanged.
4. In the Windows ZIP, test Mixed/02.livp between 01.jpg and 03.png, followed by 04.heic. Double-click [the H.264 sample](examples/LIVE-H264.livp) and try the motion control three times. The source of the clip is synthetic. Application dialogs are in Simplified Chinese.

The Photos window displays a temporary file. Save edits outside the mounted directory. The program does not intentionally persist a media copy, but Windows and Photos may use paging, history and caches. Windows HEIC decoding may be required. The original JPEG image data is reused where possible. Other supported stills are rendered to JPEG. The optional [Explorer thumbnail handler](extras/thumbnail/README.md) requires a separate, machine-wide installation with administrator consent. Existing thumbnail registrations are preserved.

Right-click a LIVP under Show more options to browse a group or export its original picture and/or video. The left trial button and normal double-click use a private, non-visible Shell view. Only the selected image is invoked after checking the page and the default handler. Test navigation before upgrading. The middle button and the explicit group context menu retain the RC 2 Explorer window. The right trial button selects the preview for a manual double-click. Microsoft Photos handles subsequent navigation. No key polling or per-arrow file launches are used. The group target is 12 images and 128 MiB of published previews. Large selected items open alone. Double-clicking a local LIVP groups adjacent files by default when the JPEG association is verified as Microsoft Photos. Choose the single-item context menu to skip nearby files. Automatic grouping skips network paths and falls back to one image when the directory cannot be listed. In compatibility mode, after Photos comes to the foreground, the app may minimize a newly created dedicated Explorer window. It never closes that window. The unsigned release candidate uses a separate per-user folder and can coexist with 1.6. Windows integration needs testing.

Run `02-Check.cmd` for diagnostics or `03-Uninstall.cmd` after closing previews. For a standalone build, run `tools\build.cmd test` or open [LivePhotoLab.csproj](LivePhotoLab.csproj) with the .NET Framework 4.8 targeting pack. Run `python tests/verify.py` for portable checks. Do not share private media or identifiable logs in issues.

[License](LICENSE) · [Dependencies](NOTICE.md) · [Privacy](SECURITY.md)
