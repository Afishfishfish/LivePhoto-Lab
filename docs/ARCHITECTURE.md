# 从 LIVP 到「动态」

入口是 [Motion.Main](../Source/Motion.cs)。用户选择文件关联后，资源管理器只传入一个带引号的文件路径。应用不接管 JPG 的默认处理方式。

```mermaid
flowchart TD
  A["双击 .livp"] --> B["索引本地相册，读取封面和视频头"]
  B --> C["挂载 WinFsp 只读目录，按需准备预览"]
  C --> D["实况按需封装为动态 JPG，普通图保留原字节"]
  D --> E["核验起始预览和视频边界"]
  E --> F["Photos 打开本次预览"]
  F --> G["窗口退出后回收内存卷"]
```

### 1. 读取与封装

[Livp.cs](../Source/Livp.cs) 在读取条目前检查 ZIP 末尾目录，限制目录为 256 KiB、最多 128 个条目。忽略隐藏条目和 macOS 辅助文件。只读取选中的两个条目，不将包内文件名用作目标路径。若包里包含多组照片和视频，按各自大小选择可能配错，尚未根据内容标识符配对。

[Motion.cs](../Source/Motion.cs) 给 JPEG 增加 APP1 XMP。模板 [Mode4.xml](../Source/Mode4.xml) 同时描述 Motion Photo 目录和 MicroVideo 偏移。两个长度字段都等于原视频字节数。常规单图 JPEG 的原 XMP 会被替换，读取到多图索引等情况时回退到 WPF 生成封面。MOV 的 QuickTime 主品牌使用 video/quicktime，其他常见路径使用 video/mp4。没有独立的视频转码阶段。

### 2. 临时卷与文件打开

2.1 默认通过 [Continuous.cs](../Source/Continuous.cs) 创建 [只读相册](../Source/ReadOnlyAlbum.cs)。启动时索引支持的普通照片和实况封面、视频头，挂载后按偏移读取。第一次读取某项时把整份预览载入 [LRU 缓存](../Source/AlbumCache.cs)。缓存目标 128 MiB，不是总内存硬上限。初始图像另做摘要与边界检查。默认由内部 Shell 视图打开，超过 12 项时等待枚举的时限从 5 秒延长到 30 秒。

仅单张及兼容模式下，[RamSession.cs](../Source/RamSession.cs) 为每次预览会话启动独立的 memfs-x64.exe 子进程，用 Job Object 约束子进程的生命周期。打开新文件后核对卷标识，确认后才写媒体字节。关闭写入句柄后重新打开预览并校验完整 SHA-256。无法核验时停止，不回退到磁盘缓存。

[PhotoShell.cs](../Source/PhotoShell.cs) 核实默认 JPG 应用是不是微软「照片」。符合条件时用 ShellExecuteExW 执行文件的默认动作，否则尝试指定已验证的微软照片文件类。均失败时在资源管理器中选中预览。开发时同一张内存样片通过协议启动曾出现重播黑屏，手动打开成功。当前版本沿用实测通过的文件打开方式。尚未确定「照片」内部原因。

### 3. 资源回收

[Watch.cs](../Source/Watch.cs) 通过窗口标题中的随机文件名和进程标识追踪预览。已匹配窗口消失约 12 秒后回收，连续隐藏约 3 分钟或从未识别到窗口满 10 分钟也会回收。窗口被复用时可能多保留一段时间。通知区域图标提供检查和手动释放操作。提前手动释放会使预览不可读。

### 4. 安装边界

[Install.cs](../Source/Install.cs) 负责当前账户下的程序文件、应用能力、文件类型、打开菜单和卸载入口。它不会写入 Windows 的 UserChoice。安装目录为 `%LOCALAPPDATA%\LivePhotoLab\Photos20`，按需相册使用同级的 Album21-随机标记，兼容挂载点位于同级的 `Ram20` 下。预检使用内嵌合成样片，验证内存封装和回读，不模拟真人点击播放。

### 5. 连续浏览和原件输出

[Album.cs](../Source/Album.cs) 使用 StrCmpLogicalW 按文件名自然排序。相邻文件跳过隐藏、系统、重解析点及离线条目。仅在兼容分组模式下，首次打开时以当前项为中心最多选取 12 张。托盘翻组从上组范围外开始，优先保留选中的文件和相邻条目，无法读取的邻居会跳过。发布总量超过 128 MiB 时收窄范围。该值只统计本组预览，不是进程峰值上限。每张都核验卷类型并回读校验。会话使用递增组内序号、原主名和同一随机后缀，托盘显示已识别的图片序号。用户可显式打开另一组，新组使用独立会话。

[Extract.cs](../Source/Extract.cs) 从外部 LIVP 文件名派生基本名称。先在用户选择的目录写入临时文件，再以不覆盖的方式更名。两项共用编号。若第二项写入中断，第一项仍然保留。

### 6. 安装与升级

主程序在 HKCU 单独注册 Photos20 和 LivePhotoLab2.exe。已有 1.6 安装不迁移。再次运行时检查安装记录、原程序摘要和卸载脚本，再补齐本版缺失值。对同一注册结构的更新，先核验暂存文件，通过 File.Replace 替换并保留备份。若替换后检查失败，尝试恢复旧程序和摘要。不同注册结构需另行迁移。不会写入 Windows Store 或卸载 AppX 包。

[ThumbnailSetup.cs](../Source/ThumbnailSetup.cs) 仅在明确授权后负责整机操作。处理器放在 `%ProgramFiles%\LivePhotoLab-Thumb20`，登记 `HKLM\SOFTWARE\LivePhotoLab.Thumb20`。已注册处理器时不接管。卸载此组件时校验归属和 DLL 摘要。

[setup.c](../tools/setup/setup.c) 是独立的 x64 引导程序，携带固定的源码和资源。用临时目录调用 Windows 自带编译器，启动安装面板，等待结束后清理已知文件。编译失败保留 Build21.txt，成功后不会保留安装器临时目录中的诊断记录。若需要保留报告，在源码目录运行 02-Check.cmd。

## 2.0 的导航开发记录

以下内容记录旧版过程。2.1 默认走上方的按需相册路径，显式选择兼容模式时才使用旧分组入口。

### 7. 由资源管理器发起的连续浏览

Beta 2 在原生导航未响应时再次单独打开目标文件，实测会产生多个窗口。对照测试中，从同一个内存目录手动双击起始 JPG 后，微软「照片」能在同一窗口切图。Beta 3 移除了键盘状态检测、切换窗口和按方向调用文件打开的代码。单张仍沿用原来的文件打开入口。

[ExplorerAlbum.cs](../Source/ExplorerAlbum.cs) 调用 SHOpenFolderAndSelectItems 选中唯一的起始文件，失败时退回 explorer.exe 的 /select。若已核实微软「照片」为起始文件对应扩展名的默认应用，后台 MTA 线程会在有限时间内检查前台资源管理器视图，匹配带会话标记的文件名、可见性和唯一选择。仅首次匹配后执行一次 InvokePattern，超时或结果不明确时不再重试。收到手动打开提示时，请双击选中的文件。也可以通过 --folder 完全跳过自动调用。

切换由微软「照片」控制。窗口追踪只读标题并维护挂载生命周期，不发送按键、不关闭用户窗口。Beta 3 在一台 Windows 11 机器上通过自动打开和同窗口切图测试。

- [SHOpenFolderAndSelectItems](https://learn.microsoft.com/windows/win32/api/shlobj_core/nf-shlobj_core-shopenfolderandselectitems)
- [UI Automation ListItem](https://learn.microsoft.com/windows/win32/winauto/uiauto-supportlistitemcontroltype)

### 8. RC 1 默认入口

普通本地路径且微软「照片」为 JPG 默认应用时，双击直接进入分组。右键「仅播放这一张」使用 --single。网络路径、受限文件及无法枚举父目录的场景优先保留单张预览。显式选择连续浏览时可在资源管理器手动打开。已开始挂载后的校验失败仍会停止。

升级会核对安装文件和注册值。只将已知 Beta 菜单标题与命令成对迁移为单张入口。程序替换失败会尝试还原旧菜单。文件关联的命令、ProgID、目录和缩略图注册保持不变。

程序在调用资源管理器之前记录已有窗口句柄。首次识别到本组照片后，检查启动时间、照片前台状态、临时目录随机名、Explorer 进程、单个标签和目标 JPG，再尝试最小化这次新开的窗口。只尝试一次，手动定位模式跳过此步骤。原有窗口不会自动关闭。程序退出后可能仍有最小化的文件夹窗口。

### 9. RC 2 混合浏览

按白名单枚举本层普通照片和 LIVP。Motion.ReadPreview 对 LIVP 沿用原封装路径，对普通图只检查基本文件头、限制长度并原样读取，使用空视频段计算摘要。文件头检查不保证系统能解码。组内图片全部通过同一 MEMFS 句柄和摘要校验。普通图片不够剩余预算时延后到下一组。按键仍由「照片」处理，实际顺序还取决于临时视图的排序方式。

试用和翻组可从普通图开始，打开前核实该扩展名的默认处理程序。未核实时只定位。普通图片的系统关联保持不变。首次识别照片窗口时，若前台仍为本次启动的资源管理器，最多再等 2.5 秒。只有「照片」接管前台且原有单标签等检查都通过时才尝试最小化。

### 10. RC 3 后台相册

[QuietAlbum.cs](../Source/QuietAlbum.cs) 在主 STA 线程创建一个不显示的父窗体，并在其中初始化 IExplorerBrowser。浏览目标是本次内存卷的目录。最多轮询 5 秒，使用 IFolderView2 枚举项目，对比全部文件路径，再按实际索引选择起始图。再次检查唯一选择的完整路径以及微软「照片」默认关联。只提交一次 open 请求。后台路径不会调用 SHOpenFolderAndSelectItems、启动独立资源管理器或控制用户窗口。

程序保留内部视图直到本次预览退出，先销毁视图再释放内存卷。Shell 接受打开请求不保证「照片」会提供相邻文件导航，须实机测试。右键连续浏览使用 RC 2 的独立窗口实现。两种模式的托盘翻组分别使用 --quiet-prev/next 和 --browse-prev/next。

- [IExplorerBrowser::Initialize](https://learn.microsoft.com/windows/win32/api/shobjidl_core/nf-shobjidl_core-iexplorerbrowser-initialize)
- [IExplorerBrowser::GetCurrentView](https://learn.microsoft.com/windows/win32/api/shobjidl_core/nf-shobjidl_core-iexplorerbrowser-getcurrentview)
- [IFolderView2::InvokeVerbOnSelection](https://learn.microsoft.com/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifolderview2-invokeverbonselection)
