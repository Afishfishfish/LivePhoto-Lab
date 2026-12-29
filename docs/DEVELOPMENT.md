# 开发、测试和发布

## Windows 构建

在项目根目录打开 cmd.exe，运行以下命令。第一条只编译，第二条编译并执行离线测试。

```bat
tools\build.cmd
tools\build.cmd test
```

输出为 `build\LivePhotoLink.exe`、`build\Tests.exe` 和 `build\compile.log`。使用系统 .NET Framework 64 位编译器。Visual Studio 用户也可以用装有 .NET Framework 4.8 目标包的 MSBuild 运行以下命令。

```bat
msbuild LivePhotoLab.csproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

IDE 构建输出在 `build\msbuild\Release`。入口与安装包保持一致，运行时可接收单个 LIVP 路径。不带参数会弹出文件选择框。安装程序与应用共享主入口，编译本身不会改动注册表。

| 参数 | 行为 |
| --- | --- |
| `--open` | 文件选择或单文件打开，并记录诊断 |
| `--manual` | 在资源管理器定位内存预览 |
| `--setup` | 安装到当前账户并引导设置关联 |
| `--check` | 执行带内存卷的预检 |
| `--remove` | 卸载入口，日常使用根目录的卸载脚本 |

安装时若已有相同版本，程序会检查已有文件并补齐缺失的注册项，不替换已有可执行文件。开发时请直接运行 build 下的程序。发布新版本前应单独设计升级与回滚流程。

## 自动测试

- [Tests.cs](../tests/Tests.cs) 与应用源码一起编译，用独立入口调用实际 ZIP 读取和封装逻辑，检查两份合成样片的摘要、视频一致性、XMP 重复写入、隐藏条目、封面读取和无效输入。无需安装、挂载或联网。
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
5. 试验卸载并确认其他程序注册、旧缩略图组件及原图都保留。Windows 可能需要重新选择默认打开方式。

## 发布

使用 `python tools/package.py` 生成可解压安装的源码 ZIP 和 SHA-256 文件。打包器按白名单取文件，不收集调试日志或个人照片。提交版本前在干净的 Windows 账户检查实际安装、回放和卸载。不要声称未经实测的系统已受支持。

仓库中的 `Source/Sample.livp` 是预检摘要的输入。不要随意重新压缩、转码或替换。需要更新时，在专用的空目录中使用 [make-media.sh](../tools/make-media.sh) 生成无声测试素材，再明确更新内嵌样片、摘要、文档与测试。脚本使用 FFmpeg、libx264、libx265 和 DejaVu 字体，输出为 Demo.jpg、Demo.mov 和 HEVC.mov，会覆盖当前目录同名文件。不同编码器版本生成的字节可能不同。
