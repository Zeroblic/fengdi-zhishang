@echo off
setlocal
set "PLAYER=%~dp0Fief\Builds\Win64"
if exist "%PLAYER%-0.3.6\Fief.exe" (
    for /f "usebackq tokens=1,2" %%A in ("%~dp0Fief\ProjectSettings\ProjectSettings.asset") do if "%%A"=="bundleVersion:" if "%%B"=="0.3.6" set "PLAYER=%PLAYER%-0.3.6"
)
if not exist "%PLAYER%\Fief.exe" goto missing
if not exist "%PLAYER%\UnityPlayer.dll" goto missing
if not exist "%PLAYER%\Fief_Data\Managed\Assembly-CSharp.dll" goto missing
if /i "%~1"=="--check" (
    echo Ready: "%PLAYER%\Fief.exe"
    exit /b 0
)
start "" /D "%PLAYER%" "%PLAYER%\Fief.exe"
exit /b %errorlevel%

:missing
echo Windows build not found or incomplete. See README.md.
echo Unity 6000.7.1f1: Tools / Fief / Build Windows demo
if /i not "%~1"=="--check" pause
exit /b 1
