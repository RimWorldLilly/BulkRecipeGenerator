@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK 10 is required.
    exit /b 1
)

dotnet --list-sdks | findstr /R "^10\." >nul
if errorlevel 1 (
    echo ERROR: .NET SDK 10 was not found.
    exit /b 1
)

set "GAME_ROOT=..\.."
set "HARMONY_PATH=%GAME_ROOT%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"

if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: RimWorld Assembly-CSharp.dll not found: "%GAME_ROOT%\Assembly-CSharp.dll"
    exit /b 1
)
if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: RimWorld UnityStubs.dll not found: "%GAME_ROOT%\UnityStubs.dll"
    exit /b 1
)
if not exist "%HARMONY_PATH%" (
    echo ERROR: Harmony 3.0 for RimWorld 1.7 not found: "%HARMONY_PATH%"
    exit /b 1
)

dotnet build "Source\Ad2mod\Ad2mod.csproj" --configuration Release --nologo
exit /b %ERRORLEVEL%
