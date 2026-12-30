@echo off
setlocal
pushd "%~dp0.." || exit /b 1
chcp 65001 >nul
if not exist build mkdir build
echo Building LivePhoto Lab 2.1 RC1 ...
set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
set "GAC=%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL"
set "COMP=%FW%\System.IO.Compression.dll"
if not exist "%COMP%" for /d %%G in ("%GAC%\System.IO.Compression\v4.0_*") do if exist "%%~fG\System.IO.Compression.dll" set "COMP=%%~fG\System.IO.Compression.dll"
if not exist "%CSC%" goto fail
set "LP21="
if exist "%ProgramFiles%\WinFsp\bin\winfsp-msil.dll" set LP21=/define:STREAM21 /r:"%ProgramFiles%\WinFsp\bin\winfsp-msil.dll"
if exist "%ProgramFiles(x86)%\WinFsp\bin\winfsp-msil.dll" set LP21=/define:STREAM21 /r:"%ProgramFiles(x86)%\WinFsp\bin\winfsp-msil.dll"
"%CSC%" /nologo /noconfig /nostdlib+ %LP21% /platform:x64 /target:winexe /optimize+ /codepage:65001 /lib:"%FW%" /lib:"%FW%\WPF" /r:mscorlib.dll /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:"%COMP%" /r:System.Xml.dll /win32icon:Source\Live.ico /out:build\LivePhotoLab2.exe Source\PhotoShell.cs Source\Motion.cs Source\Install.cs Source\RamSession.cs Source\Watch.cs Source\Livp.cs Source\Album.cs Source\AlbumCache.cs Source\ReadOnlyAlbum.cs Source\Continuous.cs Source\ReleaseCheck.cs Source\ExplorerAlbum.cs Source\QuietAlbum.cs Source\Extract.cs Source\Dashboard.cs Source\ThumbnailSetup.cs /resource:extras\thumbnail\LivpThumb02.dll,Lab.Native /resource:Source\Mode4.xml,Mode4.xml /resource:Source\Sample.livp,Test.livp >build\compile.log 2>&1
if errorlevel 1 goto fail
if /i not "%~1"=="test" goto done
"%CSC%" /nologo /noconfig /nostdlib+ %LP21% /platform:x64 /target:exe /main:LivePhotoLab.Tests /optimize+ /codepage:65001 /lib:"%FW%" /lib:"%FW%\WPF" /r:mscorlib.dll /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:"%COMP%" /r:System.Xml.dll /win32icon:Source\Live.ico /out:build\Tests.exe tests\Tests.cs Source\PhotoShell.cs Source\Motion.cs Source\Install.cs Source\RamSession.cs Source\Watch.cs Source\Livp.cs Source\Album.cs Source\AlbumCache.cs Source\ReadOnlyAlbum.cs Source\Continuous.cs Source\ReleaseCheck.cs Source\ExplorerAlbum.cs Source\QuietAlbum.cs Source\Extract.cs Source\Dashboard.cs Source\ThumbnailSetup.cs /resource:extras\thumbnail\LivpThumb02.dll,Lab.Native /resource:Source\Mode4.xml,Mode4.xml /resource:Source\Sample.livp,Test.livp >>build\compile.log 2>&1
if errorlevel 1 goto fail
build\Tests.exe
if errorlevel 1 goto fail
:done
popd
exit /b 0
:fail
if exist build\compile.log type build\compile.log
popd
exit /b 1
