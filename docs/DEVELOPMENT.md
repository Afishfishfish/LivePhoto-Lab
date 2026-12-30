# 开发、测试和发布

## Windows 构建

在项目根目录打开 cmd.exe，运行以下命令。第一条只编译，第二条编译并执行离线测试。

```bat
tools\build.cmd
tools\build.cmd test
```

输出为 `build\LivePhotoLab2.exe`、`build\Tests.exe` 和 `build\compile.log`。使用系统 .NET Framework 64 位编译器。Visual Studio 用户也可以用装有 .NET Framework 4.8 目标包的 MSBuild 运行以下命令。

```bat
msbuild LivePhotoLab.csproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

IDE 构建输出在 `build\msbuild\Release`。入口与安装包保持一致，运行时可接收单个 LIVP 路径。不带参数会弹出文件选择框。安装程序与应用共享主入口，编译本身不会改动注册表。

| 参数 | 行为 |
| --- | --- |
| `--quiet` | 在内部 Shell 视图启动混合相册，与双击分组相同 |
| `--browse` | 使用 MEMFS 兼容入口打开可见的资源管理器 |
| `--quiet-prev` 和 `--quiet-next` | 通过后台相册换组 |
| `--single` | 仅读取一张，不枚举同目录照片 |
| `--browse-prev` 和 `--browse-next` | 托盘按上一组末项或下一组首项打开 |
| `--folder` | 仅在资源管理器定位本组起始照片，由用户双击 |
| `--extract` | 显式保存选定原件 |
| `--verify` | 校验嵌入样片和原生 DLL，无需挂载、写注册表或启动照片 |
| `--open` | 文件选择或单文件打开，并记录诊断 |
| `--manual` | 在资源管理器定位内存预览 |
| `--setup` | 安装到当前账户并引导设置关联 |
| `--check` | 执行带内存卷的预检 |
| `--remove` | 卸载入口，日常使用根目录的卸载脚本 |

2.1 沿用 2.0 目录和 ProgID，可与 1.6 并存。构建前安装 WinFsp Developer 才会启用 STREAM21。缺少驱动库时只能构建离线测试和诊断面板。安装机制见[设计说明](ARCHITECTURE.md)。将托管程序命名为 Setup21.exe 后，无参数默认进入安装面板。Windows CI 会生成此版本的构件供测试。

## 单文件安装器

在 Debian 13 x86-64、GCC 14、binutils 2.44、libLLVM 19、Python 3、FFmpeg 和 DejaVu 字体环境下运行。第二条也会运行第一条。

```sh
python3 tools/setup/build.py
python3 tools/setup/package.py
```

引导程序的 Windows API 模拟测试覆盖直接编译、GAC 回退、编译失败、缺失编译器、写入失败、试用返回错误、安装面板启动失败和编译器启动失败、缺少 WinFsp 托管库及备用安装路径。生成的 Windows 压缩包内有 30 张混排样片，含 11 张实况。打包器对解压后的样片运行 tests/verify21.py。可从 Windows PowerShell 测试 EXE 的离线编译路径，全程不安装。退出码 0 表示成功。

```powershell
$p = Start-Process .\LivePhotoLab-2.1.0-rc.1-x64.exe -ArgumentList '--verify' -Wait -PassThru
$p.ExitCode
```

## 自动测试

- [Tests.cs](../tests/Tests.cs) 与应用源码一起编译，用独立入口调用实际 ZIP 读取和封装逻辑，检查两份合成样片的摘要、视频一致性、XMP 重复写入、隐藏条目、封面读取和无效输入。另验证提取字节、重名保护、非递归排序和嵌入资源。无需安装、挂载或联网。
- [verify.py](../tests/verify.py) 使用 Python 3.10+ 标准库独立构造两份样片的预期结果，并检查 XML、预检摘要和编译输入。它不能验证 C# 在 Windows 上的实际行为。
- [CI](../.github/workflows/ci.yml) 在 Windows 上编译和测试，在 Linux 上检查样片与原生缩略图模拟调用。CI 不申请管理员权限，不安装 WinFsp，也不启动图形应用。

```sh
python3 tests/verify.py
mkdir -p build
gcc -std=gnu17 -O2 tests/thumbnail_mock.c -o build/mock
build/mock examples/LIVE-H264.livp Source/Sample.livp
```

## 手工验收

1. 在测试账户确认普通 JPG 能用微软「照片」打开，记录当前 LIVP 关联和已有缩略图。
2. 安装主程序，确认 Windows 只提示选择 LIVP 的默认程序。运行 02-Check.cmd。
3. 对两份样片各播放三次，等待画面返回封面。HEVC 样片需要本机解码支持。再测试中文路径、空格、只读文件和两个并行窗口。
4. 关闭其中一张，约 12 秒后确认另一张仍可读取。检查原文件摘要和目录，确保未写出媒体副本。
5. 分别从 2.0.0 和 2.1 RC1 升级并检查原关联和文件路径。试用 Demo 中的 12.livp，跨过 12/13、24/25 后回看，再用真实相册测试 JPG、PNG、HEIC 混排与动态播放。检查只打开一个窗口，无额外资源管理器。分别验证兼容试用和手动定位。测试损坏邻居、中文路径和空格。确认预览时拒绝替换，安装后挂载失败时尝试恢复旧程序和注册值。
6. 选定空目录提取原件两次，比对字节和编号。重新运行安装器测试修复。分别测试已有与无缩略图环境，检查取消授权和可选组件独立移除。
7. 试验卸载并确认其他程序注册、旧缩略图组件及原图都保留。Windows 可能需要重新选择默认打开方式。

## 发布

正式版文件版本是 2.1.0.11，RC1 为 2.1.0.10，沿用 Photos20 路径和 ProgID，迁移 2.0.0 的显示名称和版本。

运行 python tools/setup/package.py 生成 Windows x64 主安装包与 .sha256 校验文件。发布说明见 [2.1.0](RELEASE-v2.1.0.md)。使用 python tools/package.py 生成备用 CMD 源码安装包和校验文件。打包器按白名单取文件，不收集调试日志或个人照片。提交版本前在干净的 Windows 账户检查实际安装、回放和卸载。不要声称未经实测的系统已受支持。

仓库中的 `Source/Sample.livp` 是预检摘要的输入。不要随意重新压缩、转码或替换。需要更新时，在专用的空目录中使用 [make-media.sh](../tools/make-media.sh) 生成无声测试素材，再明确更新内嵌样片、摘要、文档与测试。脚本使用 FFmpeg、libx264、libx265 和 DejaVu 字体，输出为 Demo.jpg、Demo.mov 和 HEVC.mov，会覆盖当前目录同名文件。不同编码器版本生成的字节可能不同。
