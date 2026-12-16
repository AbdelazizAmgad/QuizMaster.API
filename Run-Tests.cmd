@echo off
setlocal
pushd "%~dp0"
set "DOTNET_NOLOGO=1"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
echo Building QuizMaster and running isolated tests. Please wait...
echo QuizMaster local checks > Results.txt
where dotnet >nul 2>&1
if errorlevel 1 (
 echo BLOCKED - .NET 10 SDK is required. >> Results.txt
 goto finish
)
dotnet run --project Runner\Runner.csproj --no-launch-profile >> Results.txt 2>&1
if errorlevel 1 echo Check the FAIL or BLOCKED lines above. >> Results.txt
:finish
type Results.txt
start "" notepad.exe "%CD%\Results.txt"
popd
pause
