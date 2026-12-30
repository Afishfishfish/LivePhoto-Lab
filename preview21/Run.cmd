@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
echo LivePhoto Lab 2.1 Beta 1 - PORTABLE
echo No installation, no association changes. Keep this console open.
if not exist build mkdir build
set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
set "GAC=%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL"
set "COMP=%FW%\System.IO.Compression.dll"
if not exist "%COMP%" for /d %%G in ("%GAC%\System.IO.Compression\v4.0_*") do if exist "%%~fG\System.IO.Compression.dll" set "COMP=%%~fG\System.IO.Compression.dll"
if not exist "%CSC%" goto missing
set "LP21_API="
set "MEM="
for %%D in ("%ProgramFiles(x86)%\WinFsp\bin" "%ProgramFiles%\WinFsp\bin") do (
 if exist "%%~D\winfsp-msil.dll" set "LP21_API=%%~D\winfsp-msil.dll"
 if exist "%%~D\memfs-x64.exe" set "MEM=1"
)
set "TRIALEXE=build\Lab21-%RANDOM%-%RANDOM%.exe"
if exist "%TRIALEXE%" exit /b 1
set "ARGS=/nologo /noconfig /nostdlib+ /platform:x64 /target:exe /main:LivePhotoLab.Trial /define:TRIAL21 /optimize+ /codepage:65001 /lib:"%FW%" /lib:"%FW%\WPF" /r:mscorlib.dll /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:"%COMP%" /r:System.Xml.dll /win32icon:Source\Live.ico /out:%TRIALEXE% Source\PhotoShell.cs Source\Motion.cs Source\Install.cs Source\RamSession.cs Source\Watch.cs Source\Livp.cs Source\Album.cs Source\ExplorerAlbum.cs Source\QuietAlbum.cs Source\Extract.cs Source\Dashboard.cs Source\ThumbnailSetup.cs /resource:extras\thumbnail\LivpThumb02.dll,Lab.Native /resource:Source\Mode4.xml,Mode4.xml /resource:Source\Sample.livp,Test.livp preview21\Cache.cs preview21\Trial.cs preview21\ReadOnlyAlbum.cs"
if /i "%~1"=="batch" goto fallback
if not defined LP21_API goto nodll
echo WinFsp managed API detected. Compiling the streaming provider...
"%CSC%" /define:STREAM21 /r:"%LP21_API%" %ARGS% >build\stream-build.txt 2>&1
if not errorlevel 1 goto run
powershell.exe -NoProfile -NonInteractive -Command "try { $a=[Reflection.Assembly]::LoadFrom($env:LP21_API); $a.FullName; $a.GetType('Fsp.FileSystemBase').GetMethods() | Where-Object { $_.Name -in @('ReadDirectoryEntry','GetFileInfo','Read','GetSecurity','GetSecurityByName','Open','GetVolumeInfo') } | ForEach-Object { $_.ToString() } } catch { $_.Exception.GetType().FullName }" >>build\stream-build.txt
type build\stream-build.txt
echo [WARN] Managed provider build failed. Keep build\stream-build.txt for diagnosis.
goto fallback
:nodll
echo [WARN] No winfsp-msil.dll in WinFsp\bin.
:fallback
if not defined MEM goto winfsp
echo [MEMFS] Compatibility test only. This mode preloads a bounded group.
"%CSC%" %ARGS% >build\memfs-build.txt 2>&1
if not errorlevel 1 goto run
type build\memfs-build.txt
exit /b 1
:run
"%TRIALEXE%" %1
set "TRIAL_RC=%errorlevel%"
if exist "%TRIALEXE%" del /q "%TRIALEXE%"
exit /b %TRIAL_RC%
:winfsp
echo WinFsp is missing. Install WinFsp with Developer selected.
choice.exe /C YN /N /M "Open the WinFsp download page? [Y/N] "
if "%errorlevel%"=="1" start "" "https://winfsp.dev/rel/"
exit /b 1
:missing
echo Missing x64 .NET Framework compiler.
exit /b 1
