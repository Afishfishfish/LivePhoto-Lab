# LivePhoto Lab

**在 Windows 11 上双击 `.livp`，用微软「照片」里的「动态」按钮播放实况照片。**

[安装](#安装) · [开发与测试](docs/DEVELOPMENT.md) · [工作原理](docs/ARCHITECTURE.md) · [English](README.en.md) · [MIT](LICENSE)

![合成实况照片的动画预览，彩色背景上的白点从左向右移动](docs/media/live.webp)

*上图展示仓库自带的合成样片。你也可以用 [H.264 样片](examples/LIVE-H264.livp) 试播。*

LivePhoto Lab 从 ZIP 结构的 LIVP 里读取照片和视频，在 WinFsp 内存卷上临时生成一张动态 JPG，再用 Windows 文件打开操作交给微软「照片」。原视频直接封装，不转码。原件只读，相册旁边不会多出 JPG 或 MOV。

## 安装

适用于 **Windows 11 x64**。需要微软「照片」、本机可用的媒体解码器和 [WinFsp](https://winfsp.dev/rel/)。安装 WinFsp 时请勾选 **Developer**，其中包含 [MEMFS](https://github.com/winfsp/winfsp#installation)。如果你已有可用的 v1.6，无需重装。

1. 在仓库页面选 **Code → Download ZIP**，完整解压到本地可写目录。
2. 双击 [01-Install.cmd](01-Install.cmd)。它用 Windows 自带的 .NET Framework 编译器生成程序，随后检查内置样片和内存卷。主程序仅安装到当前账户。
3. 在默认应用设置中，把 **.livp** 关联到 **LivePhoto Lab 1.6**。保留原本的 JPG 默认设置。如果没有出现选项，右键一张 LIVP，选「打开方式 → 选择其他应用 → LivePhoto Lab 1.6 → 始终」。
4. 双击 [examples/LIVE-H264.livp](examples/LIVE-H264.livp)，点「动态」。白点移动后应回到封面。连续试三次，可以检查重播。

若只想试用，先运行 `tools\build.cmd`，再把样片拖到 `build\LivePhotoLink.exe`。这条路径不注册文件关联。WinFsp 和微软「照片」仍需就绪。

> [!IMPORTANT]
> 「照片」打开的是内存里的临时文件，标题通常以 `MVIMG_` 开头。请把需要保留的编辑结果另存到普通目录。关闭匹配窗口约 12 秒后，程序会释放该预览。Windows 自身的缓存、分页和最近使用记录不在本工具的控制范围内。

## 支持范围

| 内容 | 行为 |
| --- | --- |
| 输入 | ZIP 结构的 LIVP。选择包内最大的合格封面和视频，各取一份 |
| 封面 | 常规单图 JPEG 保留图像编码并替换 XMP。HEIC、HEIF、PNG 等需通过系统解码后生成 JPEG 预览 |
| 视频 | MOV、MP4、M4V 保留原始字节和已有音轨。实际播放取决于系统解码器和「照片」版本 |
| 限制 | 单包最多 256 MiB、128 个条目。封面最多 48 MiB，视频最多 192 MiB。只处理可信来源的本地文件 |
| 缩略图 | 主程序保留已经注册的处理器。全新安装不会自动增加缩略图，旧版原生组件的[研究源码](extras/thumbnail/README.md)单独提供 |

本项目是独立的文件打开工具。它不会修改微软「照片」的程序文件，也不包含 HEVC 解码器。实机反馈来自 Windows 11 IoT Enterprise LTSC 2024 x64 的一个环境。其他版本及不同手机的封装仍需测试。

## 检查和卸载

| 入口 | 用途 |
| --- | --- |
| [02-Check.cmd](02-Check.cmd) | 核对安装文件、LIVP 默认应用、已有缩略图注册、样片封装和内存卷。输出 `Check16.txt` |
| [03-Uninstall.cmd](03-Uninstall.cmd) | 关闭预览，等约 15 秒后运行。仅删除本版安装的程序和匹配的注册值 |
| [README.txt](README.txt) | 随 v1.6 安装包提供的离线说明，包含手动指定程序路径的方法 |

如果「照片」里看不到「动态」，先用 H.264 样片区分文件关联和解码问题。若只在重播时黑屏，请核对是否还关联旧版本。更多步骤见[排障指南](docs/TROUBLESHOOTING.md)。

## 开发

```bat
tools\build.cmd test
```

Windows 上这条命令构建应用并测试实际 C# 封装路径，无需启动 WinFsp 或「照片」。也可用 Visual Studio 打开 [LivePhotoLab.csproj](LivePhotoLab.csproj)。其他系统可以使用 Python 3.10+ 运行 `python tests/verify.py` 做样片及工程一致性检查。

欢迎提交可复现的问题和小范围改进。请先阅读[贡献指南](CONTRIBUTING.md)和[隐私说明](SECURITY.md)。未经授权不要上传个人照片或包含账户路径的日志。

## 许可

项目按 [MIT License](LICENSE) 发布。独立安装的 WinFsp、微软「照片」和系统编解码器遵循各自的许可。详见 [NOTICE.md](NOTICE.md)。
