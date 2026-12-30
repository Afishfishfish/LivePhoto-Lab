> **开发分支 · [2.1 RC1 试用与升级](docs/RELEASE-v2.1.0-rc.1.md)**。此处源码含按需浏览。下方下载与图示仍对应已发布的 2.0.0。

<p align="center"><strong>简体中文</strong> &nbsp; · &nbsp; <a href="README.en.md">English</a></p>

<img src="docs/media/banner-zh.jpg" alt="LivePhoto Lab · 在微软「照片」里播放 LIVP 实况照片" width="100%">

<p align="center">
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases/latest"><img src="https://img.shields.io/github/v/release/Afishfishfish/LivePhoto-Lab?color=087668" alt="Latest release"></a>
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/actions/workflows/ci.yml"><img src="https://github.com/Afishfishfish/LivePhoto-Lab/actions/workflows/ci.yml/badge.svg?branch=main" alt="Build and test"></a>
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases"><img src="https://img.shields.io/github/downloads/Afishfishfish/LivePhoto-Lab/total?color=2476ad" alt="Release downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-087668" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip"><img src="docs/media/download-zh.png" width="258" alt="下载 Windows x64 版"></a>
</p>

**双击一张 `.livp`，在微软「照片」里点「动态」就能播放。** 按 ← 或 → 浏览同一文件夹里的 JPG、LIVP、PNG 和 HEIC，默认不会弹出额外的资源管理器窗口。

[v2.0.0 发布说明](https://github.com/Afishfishfish/LivePhoto-Lab/releases/tag/v2.0.0) · [安装包校验](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip.sha256) · [常见问题](docs/TROUBLESHOOTING.md) · [反馈问题](https://github.com/Afishfishfish/LivePhoto-Lab/issues/new?template=bug.yml)

LivePhoto Lab 用 WinFsp 内存盘生成临时预览，保留原视频和音轨，不在相册里多存一份照片。

![混合浏览示意，依次显示 01.jpg、带移动圆点的 02.livp、03.png 和 04.heic](docs/media/mixed.gif)

*操作示意图使用安装包里的 Mixed 样片。右侧高亮表示当前文件，02.livp 的动画来自它自带的视频。*

## 第一次使用

准备 **Windows 11 x64**、**微软「照片」** 和 [WinFsp](https://winfsp.dev/rel/)。安装 WinFsp 时勾选 **Developer**。若安装面板已显示「已检测到 MEMFS x64」，可沿用现有安装。HEIC 和 HEVC 需要系统解码支持。

1. **下载并解压**　从 [v2.0.0 发布页](https://github.com/Afishfishfish/LivePhoto-Lab/releases/tag/v2.0.0) 下载 `LivePhoto-Lab-v2.0.0-Windows-x64.zip`，核对 [SHA-256](https://github.com/Afishfishfish/LivePhoto-Lab/releases/download/v2.0.0/LivePhoto-Lab-v2.0.0-Windows-x64.zip.sha256) 后完整解压。运行 `LivePhotoLab-2.0.0-x64.exe`。安装程序未签名，会调用本机的 64 位 .NET Framework 编译器。
2. **试一下**　点 **无弹窗试用**，打开 `Mixed/02.livp`。点「动态」看圆点移动，按 ← 看 JPG，再按 → 依次回到 LIVP、切到 PNG 和 HEIC。试用不会修改文件关联。
3. **安装或升级**　关掉预览，等约 15 秒，重新打开安装程序。首次安装点 **安装 2.0**，已有 2.0 测试版则点 **更新或修复 2.0**。可以保留 1.6。
4. **设置默认应用**　点 **默认应用设置**，将 `.livp` 设为 **LivePhoto Lab 2.0**。要在同一个窗口混合浏览，确认 `.jpg` 默认用 **微软「照片」** 打开。程序会保留普通照片的关联。

![根据 2.0.0 安装面板绘制的示意图。左下角可先试用，随后安装并设置默认应用](docs/media/setup-zh.png)

资源管理器里的 **缩略图** 可选装。安装主程序后，点「安装缩略图」并授予管理员权限。若已有缩略图处理器，程序会保留它。

## 看照片时常用的操作

| 想做什么 | 在哪里操作 |
| --- | --- |
| 浏览下一组 | 右键任务栏通知区域的实况图标，选上一组或下一组。每组最多 12 张 |
| 只看当前一张 | 右键 LIVP → 显示更多选项 → 仅播放这一张 · 2.0 |
| 从一张 JPG 开始 | 在安装面板点「无弹窗试用」，选这张照片。直接双击 JPG 仍由原来的默认应用打开 |
| 导出原图或视频 | 右键 LIVP → 显示更多选项 → 提取原图和视频…，选保存目录。遇到同名文件会自动编号 |
| 方向键无法切图 | 确认 JPG 默认用微软「照片」打开，再试「兼容试用」。兼容模式会显示临时目录 |
| 只有静态画面 | 先试 `Mixed/02.livp` 或 [H.264 样片](examples/LIVE-H264.livp)。若样片能动，检查原视频的编码和系统解码器 |

> [!IMPORTANT]
> **编辑后请另存到普通文件夹。** 微软「照片」打开的是临时预览。检测到对应窗口消失约 12 秒后，程序会释放这组预览。Windows 和「照片」仍可能保留系统缓存、最近使用记录或分页数据。

<details>
<summary><strong>为什么一次只看到部分照片？</strong></summary>

程序只扫描当前文件夹，把相邻照片按文件名自然升序分组（2 在 10 前），不跟随资源管理器的自定义排序。每组最多 12 张，预览合计以 128 MiB 为目标。较大的实况照片可以单独打开。切换到另一组会创建独立会话，解码和并行预览会额外占用内存。

双击网络路径的 LIVP 时默认只读当前文件。程序枚举相邻文件时跳过隐藏、系统、脱机和重解析点条目。最终顺序和可用格式取决于微软「照片」。需要手动定位时，可选「仅定位，由我双击」后用「打开方式 → 照片」。

</details>

<details>
<summary><strong>支持的文件格式、大小限制和内存管理</strong></summary>

| 输入 | 支持范围 |
| --- | --- |
| LIVP | 单包最多 256 MiB，最多 128 个条目。读取最大的合格封面和视频各一份 |
| 封面 | JPEG 尽量保留原图像编码并替换 XMP。HEIC、HEIF、PNG 等经系统解码后生成 JPEG 预览。封面上限 48 MiB |
| 内嵌视频 | MOV、MP4、M4V，上限 192 MiB。能否播放取决于系统编解码器及微软「照片」版本 |
| 普通照片 | JPG、JPEG、JPE、HEIC、HEIF、PNG、WebP、GIF、BMP、TIF、TIFF、AVIF，单张最多 128 MiB。独立视频和边车文件跳过 |

程序把封面和原视频封装为动态 JPG，并在 WinFsp 内存卷中核验预览。普通照片按原始字节读取。预览文件名含组内序号、原文件主名和会话标记，过长时会截短。窗口持续隐藏 3 分钟或无法识别达 10 分钟也会触发释放。右键托盘图标可手动释放本次预览。

</details>

## 自检和卸载

当前用户的安装目录为 `%LOCALAPPDATA%\LivePhotoLab\Photos20`。在安装面板点 **自检** 可以检查文件关联、样片和内存盘读写。关闭所有预览并等待约 15 秒后，可用面板或 Windows「已安装的应用」卸载。缩略图组件可以单独移除。WinFsp 和 1.6 会保留。

## 从源码运行

解压源码，在 Windows 上运行 [01-Install.cmd](01-Install.cmd)。[02-Check.cmd](02-Check.cmd) 和 [03-Uninstall.cmd](03-Uninstall.cmd) 分别用于诊断和卸载。

- Windows 下运行 **tools\build.cmd test** 编译应用和离线 C# 测试，也可使用 [Visual Studio 工程](LivePhotoLab.csproj)。
- 其他系统可运行 **python tests/verify.py** 检查样片、接口和项目一致性。
- [开发与测试](docs/DEVELOPMENT.md) · [设计说明](docs/ARCHITECTURE.md) · [贡献指南](CONTRIBUTING.md) · [隐私说明](SECURITY.md)

本项目独立于微软，不修改「照片」的程序文件。项目代码和合成样片按 [MIT](LICENSE) 发布。WinFsp、微软「照片」和系统解码器需要另行安装，详见 [NOTICE.md](NOTICE.md)。

[版本记录](CHANGELOG.md) · [主页素材](docs/media/README.md)
