@echo off
setlocal
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
if not exist "%EDITOR%" (
  echo Open the Fief folder with Unity 6000.7.1f1, then Tools / Fief / Connect local Codex.
  pause
  exit /b 1
)
set "UNITY_MCP_DISABLE_TELEMETRY=1"
"%EDITOR%" -projectPath "%~dp0Fief" -executeMethod FiefBuild.Connect
