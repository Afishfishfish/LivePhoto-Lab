# 从 LIVP 到「动态」

入口是 [Motion.Main](../Source/Motion.cs)。用户选择文件关联后，资源管理器只传入一个带引号的文件路径。应用不接管 JPG 的默认处理方式。

```mermaid
flowchart TD
  A["双击 .livp"] --> B["读取 ZIP 中的封面和视频"]
  B --> C["保留 JPEG 图像数据<br/>或生成 JPEG 封面"]
  C --> D["写入 XMP 并附加原视频"]
  D --> E["在 MEMFS 上核验并写入动态 JPG"]
  E --> F["Photos 打开本次预览"]
  F --> G["窗口退出后回收内存卷"]
```

### 1. 读取与封装

[Livp.cs](../Source/Livp.cs) 在读取条目前检查 ZIP 末尾目录，限制目录为 256 KiB、最多 128 个条目。忽略隐藏条目和 macOS 辅助文件。只读取选中的两个条目，不将包内文件名用作目标路径。若包里包含多组照片和视频，按各自大小选择可能配错，尚未根据内容标识符配对。

[Motion.cs](../Source/Motion.cs) 给 JPEG 增加 APP1 XMP。模板 [Mode4.xml](../Source/Mode4.xml) 同时描述 Motion Photo 目录和 MicroVideo 偏移。两个长度字段都等于原视频字节数。常规单图 JPEG 的原 XMP 会被替换，读取到多图索引等情况时回退到 WPF 生成封面。MOV 的 QuickTime 主品牌使用 video/quicktime，其他常见路径使用 video/mp4。没有独立的视频转码阶段。

### 2. 临时卷与文件打开

[RamSession.cs](../Source/RamSession.cs) 为每张照片启动独立的 memfs-x64.exe 子进程，用 Job Object 约束子进程的生命周期。打开新文件后核对卷标识，确认后才写媒体字节。关闭写入句柄后重新打开预览并校验完整 SHA-256。无法核验时停止，不回退到磁盘缓存。

[PhotoShell.cs](../Source/PhotoShell.cs) 核实默认 JPG 应用是不是微软「照片」。符合条件时用 ShellExecuteExW 执行文件的默认动作，否则尝试指定已验证的微软照片文件类。均失败时在资源管理器中选中预览。开发时同一张内存样片通过协议启动曾出现重播黑屏，手动打开成功。当前版本沿用实测通过的文件打开方式。尚未确定「照片」内部原因。

### 3. 资源回收

[Watch.cs](../Source/Watch.cs) 通过窗口标题中的随机文件名和进程标识追踪预览。已匹配窗口消失约 12 秒后回收，连续隐藏约 3 分钟或从未识别到窗口满 10 分钟也会回收。窗口被复用时可能多保留一段时间。通知区域图标提供检查和手动释放操作。提前手动释放会使预览不可读。

### 4. 安装边界

[Install.cs](../Source/Install.cs) 负责当前账户下的程序文件、应用能力、文件类型、打开菜单和卸载入口。它不会写入 Windows 的 UserChoice。安装目录为 `%LOCALAPPDATA%\LivePhotoLab\Photos16`，临时挂载点位于同级的 `Ram16` 下。预检使用内嵌合成样片，验证内存封装和回读，不模拟真人点击播放。
