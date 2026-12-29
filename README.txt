LivePhoto Lab v2.0.0  ·  Windows 11 x64

安装包未签名。请核对来源与发布页 SHA-256，无需关闭系统保护。
准备好微软「照片」和 WinFsp MEMFS x64。缺少 MEMFS 时修改 WinFsp 安装，勾选 Developer。
HEIC、HEVC 等需要系统支持解码。已有可用的 WinFsp 可继续使用。

一、安装或升级

1. 关闭由旧版打开的预览，等待约 15 秒。无需卸载 1.6 或 2.0 测试版。
2. 完整解压并双击 LivePhotoLab-2.0.0-x64.exe。它使用本机 .NET Framework 编译器。
3. 点「安装 2.0」或「更新或修复 2.0」。主程序安装在当前账户的
   %LOCALAPPDATA%\LivePhotoLab\Photos20
4. 将 .livp 默认应用设为 LivePhoto Lab 2.0。JPG 已默认用微软「照片」打开时自动混合浏览。
5. 已有的缩略图功能会保留。需要时可单独安装整机缩略图组件，只有此组件需要管理员权限。

二、免安装试用

点面板左下角「无弹窗试用」，选 Mixed 里的 02.livp。
按 ← 看 JPG，按 → 回到 LIVP，点「动态」。再按两次 → 依次查看 PNG 和 HEIC。
若无法切换，改点「兼容试用」，这会打开临时文件夹。
「仅定位，由我双击」允许自行在临时相册里选择打开方式。三项试用均不改关联。

三、使用

双击本地 LIVP，按文件名顺序浏览同目录的相邻照片。每组最多 12 张，预览目标为 128 MiB。
右键托盘图标可翻组或释放本次内存。检测到照片窗口消失约 12 秒后自动回收。
正常浏览不移动原件，不在原相册生成预览文件。保留编辑结果请另存到普通文件夹。
Windows 和「照片」仍可能保留历史、缓存和分页数据。请只打开可信来源的媒体。
右键 LIVP → 显示更多选项，可单张播放、用兼容模式浏览或提取原图和视频。
普通图片双击继续使用默认应用。要从普通照片开始混合浏览，可从试用入口选择。

四、检查和卸载

点安装面板「自检」检查当前用户的安装及样片读写。若编译失败，查看提示中的 Build20.txt。
分享日志前请遮盖用户、文件和路径信息。关闭预览，等约 15 秒后在面板点「卸载 2.0」。
源码用户可用 01-Install.cmd、02-Check.cmd、03-Uninstall.cmd。CI 托管构建可运行 Setup20.exe。
项目主页 https://github.com/Afishfishfish/LivePhoto-Lab

English
Extract the ZIP, run LivePhotoLab-2.0.0-x64.exe and select 安装 2.0 or 更新或修复 2.0.
The left trial button opens Mixed/02.livp via a file picker. Set .livp to LivePhoto Lab 2.0.
For full instructions, open README.en.md on the project page.
