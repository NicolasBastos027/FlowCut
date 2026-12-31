@echo off
setlocal
cd /d "%~dp0"
dotnet build FlowCut.csproj -c Release
if errorlevel 1 exit /b 1
echo Executavel: %CD%\bin\Release\net48\FlowCut.exe
