@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
call preview21\Run.cmd batch
set "LP_RC=%errorlevel%"
popd
if not "%LP_RC%"=="0" pause
exit /b %LP_RC%
