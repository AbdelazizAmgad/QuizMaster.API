@echo off
setlocal
pushd "%~dp0"
set "DOTNET_NOLOGO=1"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
echo QuizMaster - API integration checks > PassingResults.txt
if not exist "..\QuizMaster.API\QuizMaster.API.csproj" (
 echo BLOCKED - Move the PassingChecks folder next to QuizMaster.API.slnx. >> PassingResults.txt
 goto finish
)
where dotnet >nul 2>&1
if errorlevel 1 (
 echo BLOCKED - .NET 10 SDK required. >> PassingResults.txt
 goto finish
)
echo Checking your local project with a new temporary LocalDB database.
echo Please wait for Notepad. The background submission check can take 70 seconds.
dotnet run --project AttemptChecks.csproj --no-launch-profile >> PassingResults.txt 2>&1
if errorlevel 1 echo Check FAIL, BLOCKED or build errors above. >> PassingResults.txt
:finish
type PassingResults.txt
start "" notepad.exe "%CD%\PassingResults.txt"
popd
pause
