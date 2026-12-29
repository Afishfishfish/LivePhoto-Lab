# 可选研究模块 · 资源管理器缩略图

这里保存早期 v0.2 / v0.3 使用的 x64 原生组件核心。它从 IStream 读取 ZIP 中的封面，检查大小和 CRC，交给 Windows Imaging Component 解码、缩放，再以位图返回。支持经典 ZIP 的存储和 DEFLATE 条目。

主程序不依赖此目录。已有缩略图用户无需操作。这里不提供早期的安装补丁、管理员助手或自动注册脚本，构建结果不会被自动加载。不要用它覆盖已有系统组件。

## 复核

在 x86-64 Linux 上从仓库根目录运行。构建脚本依赖 Debian 13 环境中的 GCC 14、GNU binutils 2.44、libLLVM 19 和 Python 3，使用临时目录生成中间文件。脚本针对特定工具链生成的汇编格式，其他版本可能无法构建或生成不同结果。

```sh
python3 extras/thumbnail/build.py
sha256sum build/LivpThumb02.dll
```

旧版参考 SHA-256 为 `7b7e6d33cd4caca521b7422ff453d0e850af05a6a26b99a8d9b1d41613f24052`。

[模拟测试](../../tests/thumbnail_mock.c) 用内存流和简化的 WIC 接口验证取图流程及对象释放。它不能代替真实 Windows COM、WIC 和资源管理器集成测试。请勿将此实验模块作为默认安装依赖。
