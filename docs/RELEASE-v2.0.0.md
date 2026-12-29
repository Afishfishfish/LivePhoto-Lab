双击 .livp，在微软「照片」中播放实况。现在可以用左右键在同一窗口浏览 JPG、LIVP、PNG、HEIC 等照片，默认不弹出临时文件夹。

## 安装与升级

1. 准备 Windows 11 x64、微软「照片」和 [WinFsp](https://winfsp.dev/rel/)，安装 WinFsp 时勾选 **Developer**。已有 MEMFS x64 无需重装。
2. 在下方 Assets 下载 **LivePhoto-Lab-v2.0.0-Windows-x64.zip**，核对随附的 SHA-256 后完整解压，运行 **LivePhotoLab-2.0.0-x64.exe**。可点「无弹窗试用」打开 Mixed/02.livp。
3. 关闭预览并等约 15 秒。点「安装 2.0」或「更新或修复 2.0」。将 .livp 默认应用设为 LivePhoto Lab 2.0。1.6 可保留。

## 使用提示

- JPG 默认用微软「照片」打开时，双击本地 LIVP 即可混合浏览。每组最多 12 张，预览目标为 128 MiB。右键托盘图标切换分组。
- 原视频和音轨不转码。预览保存在 WinFsp 内存卷中。检测到相应窗口消失约 12 秒后释放。编辑结果请另存。
- 右键 LIVP 可单张播放、提取原件或使用会显示文件夹的兼容模式。程序不接管普通照片关联。
- 安装程序未签名，在本机调用 .NET Framework 编译器。HEIC 和 HEVC 需系统解码支持。请只打开可信媒体。

## English

Browse mixed LIVP and still photos in the same Microsoft Photos window without opening an extra Explorer window by default. Install WinFsp with **Developer**, extract the **Windows-x64.zip** asset and run the included EXE. The unsigned launcher compiles locally. Set .livp to LivePhoto Lab 2.0 and keep Microsoft Photos as the JPEG default for automatic group browsing. Existing 2.0 users can close previews and update in place. Media playback depends on system codecs.

[中文说明](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.0.0/README.md) · [English guide](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.0.0/README.en.md) · [MIT](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.0.0/LICENSE)
