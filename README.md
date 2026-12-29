# LivePhoto Lab 2.0.0

**双击 Windows 上的 .livp 实况照片，在微软「照片」里点「动态」播放。** 同一文件夹里的 JPG、HEIC、PNG 和 LIVP 可以在一个窗口里用左右键浏览。

[下载 Windows x64 安装包](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip) · [English](README.en.md) · [版本记录](CHANGELOG.md) · [排障](docs/TROUBLESHOOTING.md) · [MIT](LICENSE)

![合成实况样片，彩色渐变背景上白点来回移动](docs/media/live.webp)

*演示使用项目自制的[实况样片](examples/LIVE-H264.livp)。*

## 安装

需要 Windows 11 x64、微软「照片」和 [WinFsp](https://winfsp.dev/rel/)。安装 WinFsp 时勾选 **Developer**，确认已安装 MEMFS x64。已有可运行的旧版时可沿用 WinFsp。播放 HEVC、查看 HEIC 等仍需要系统解码支持。

1. 在 [Releases](https://github.com/Afishfishfish/LivePhoto-Lab/releases) 下载 **LivePhoto-Lab-v2.0.0-Windows-x64.zip**，完整解压，运行 **LivePhotoLab-2.0.0-x64.exe**。安装包未签名，会在本机调用 .NET Framework 64 位编译器。请核对来源和随发布提供的 SHA-256。
2. 可以先点 **无弹窗试用**，选择 Mixed 目录中的 **02.livp**。按 ← 看 01.jpg，按 → 回到 02 并点「动态」。再按两次 → 查看 03.png 和 04.heic。正常情况下只出现「照片」窗口。试用不更改文件关联。
3. 关闭预览，等约 15 秒。再打开安装器，点 **安装 2.0**。已有 2.0 Beta 或 RC 的用户点 **更新或修复 2.0**。主程序装到当前账户的 %LOCALAPPDATA%\LivePhotoLab\Photos20，可与 1.6 并存。
4. 把 **.livp** 的默认应用设为 **LivePhoto Lab 2.0**。JPG 已默认用微软「照片」打开时，双击本地 LIVP 即可混合浏览。程序不会接管普通图片的关联。
5. 需要资源管理器缩略图时，可单独点击 **安装缩略图**。此整机组件需要管理员授权，已有缩略图处理器时会保留原设置。

## 浏览和提取

| 操作 | 结果 |
| --- | --- |
| 双击本地 LIVP | 在后台准备同目录的混合相册，优先打开所选照片。若 JPG 默认程序不同，按单张方式打开 |
| 左右方向键 | 由微软「照片」在当前组内翻页，实况照片可点「动态」 |
| 右键通知区域的实况图标 | 查看组内位置、打开上一组或下一组、定位预览文件或手动释放本次内存 |
| 右键 LIVP → 显示更多选项 → 仅播放这一张 · 2.0 | 只读当前照片，跳过相邻文件 |
| 右键 LIVP → 连续浏览同目录实况 · 2.0 | 兼容模式。会显示临时文件夹，适用于后台方式无法翻页的系统 |
| 右键 LIVP → 提取原图和视频… | 将所选原件保存到指定文件夹，不转码，遇到同名文件自动编号 |

**如何从普通照片开始？** 在安装面板的「无弹窗试用」中选择普通照片。直接双击原始 JPG 等文件仍由系统默认应用处理。如果起始格式默认应用不同，可用「仅定位，由我双击」后右键选「打开方式 → 照片」。

**为什么看不到所有照片？** 程序只扫描当前目录，按文件名自然升序选取相邻项（2 在 10 前），不跟随原窗口的自定义排序。每组最多 12 张，预览合计以 128 MiB 为目标。过大的实况照片可单独显示。解码和同时打开多组会额外占用内存。打开另一组会创建独立会话。普通双击默认跳过网络路径的分组，枚举时跳过隐藏、系统、脱机和重解析点条目。最终显示顺序与可用格式受「照片」影响。

## 文件与内存

LivePhoto Lab 读取 ZIP 结构的 LIVP，将封面与原视频封装为动态 JPG。原视频和已有音轨不重新编码。普通照片按原始字节读取。程序在 WinFsp 内存卷上核验并写入预览，保留原文件主名、组内序号和会话标记。名称过长时会截短。不会移动原件或在原相册旁生成媒体副本。

> [!IMPORTANT]
> 「照片」打开的是临时预览。要保留编辑结果，请另存到普通文件夹。检测到对应窗口消失约 12 秒后，程序会释放本组预览。窗口持续隐藏 3 分钟或始终无法识别达 10 分钟也会触发释放。系统缓存、最近使用记录和分页文件由 Windows 和「照片」管理。

| 输入 | 支持范围 |
| --- | --- |
| LIVP | 单包最多 256 MiB，最多 128 个条目。读取最大的合格封面和视频各一份 |
| 封面 | JPEG 尽量保留原图像编码并替换 XMP。HEIC、HEIF、PNG 等经系统解码后生成 JPEG 预览。封面上限 48 MiB |
| 内嵌视频 | MOV、MP4、M4V，上限 192 MiB。能否播放取决于系统编解码器及微软「照片」版本 |
| 普通照片 | JPG、JPEG、JPE、HEIC、HEIF、PNG、WebP、GIF、BMP、TIF、TIFF、AVIF，单张最多 128 MiB。独立视频和边车文件跳过 |

## 自检和卸载

打开安装面板点「自检」，可核对安装记录、关联、样片封装及内存卷读写。若混合浏览异常，可用「兼容试用」对照。关闭所有预览并等待约 15 秒后，可用面板或 Windows「已安装的应用」卸载。缩略图组件可单独移除，WinFsp 和 1.6 保留。

## 从源码运行

解压源码，在 Windows 上运行 [01-Install.cmd](01-Install.cmd)。[02-Check.cmd](02-Check.cmd) 和 [03-Uninstall.cmd](03-Uninstall.cmd) 分别用于诊断和卸载。

- Windows 下运行 **tools\build.cmd test** 编译应用和离线 C# 测试，也可使用 [Visual Studio 工程](LivePhotoLab.csproj)。
- 其他系统可运行 **python tests/verify.py** 检查样片、接口和项目一致性。
- [开发与测试](docs/DEVELOPMENT.md) · [设计说明](docs/ARCHITECTURE.md) · [贡献指南](CONTRIBUTING.md) · [隐私说明](SECURITY.md)

本项目独立于微软，不修改「照片」的程序文件。项目代码和合成样片按 [MIT](LICENSE) 发布。WinFsp、微软「照片」和系统解码器需要另行安装，详见 [NOTICE.md](NOTICE.md)。
