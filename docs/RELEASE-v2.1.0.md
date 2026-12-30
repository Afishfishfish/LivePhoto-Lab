双击本地 .livp，用微软「照片」的「动态」按钮播放实况。现在按左右键就能在同一个窗口浏览整个文件夹中可读取的 JPG、LIVP、PNG 和 HEIC，无需每 12 张切换一组。

## 本版改进

- 打开时先索引当前目录，按需读取预览。右键托盘图标可查看相册张数与缓存统计。128 MiB 是预览缓存目标，实际内存还取决于解码和并行会话。
- 默认不弹出资源管理器，不在相册里生成媒体副本。原视频和音轨保持不变。关闭对应窗口后通常约 12 秒释放预览。
- 支持从 2.0.0 和 2.1 RC1 原位升级，保留已有打开方式标识。安装面板可选检查 GitHub 正式版，默认关闭。

## 安装与升级

1. 准备 Windows 11 x64、微软「照片」和 [WinFsp](https://winfsp.dev/rel/)。安装 WinFsp 时勾选 **Developer**。若面板已检测到按需组件和 MEMFS，可沿用现有安装。
2. 从下方 Assets 下载 **LivePhoto-Lab-v2.1.0-Windows-x64.zip**，核对随附的 SHA-256 后完整解压。运行 **LivePhotoLab-2.1.0-x64.exe**。可点「按需试用」打开 Demo/12.livp，用方向键翻到 13 和 25。
3. 关闭所有预览，等约 15 秒。重新打开安装面板，按提示安装或升级。RC1 用户点「升级到 2.1.0 正式版」，无需卸载。
4. 点「自检」。将 .livp 默认应用设为 LivePhoto Lab 2.1，确认 JPG 默认使用微软「照片」。已正确关联时无需重设。

安装器未签名，使用本机 .NET Framework 编译器。HEIC 和 HEVC 需要系统解码支持。预览只读，编辑后请另存。如遇兼容性问题，可右键原件选择「兼容浏览 · 2.1」，该模式会显示资源管理器并保留 12 张分组。

[使用说明](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.1.0/README.md) · [排障](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.1.0/docs/TROUBLESHOOTING.md) · [MIT](https://github.com/Afishfishfish/LivePhoto-Lab/blob/v2.1.0/LICENSE)
