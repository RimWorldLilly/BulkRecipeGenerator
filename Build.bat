@echo off
setlocal
cd /d "%~dp0"

dotnet --list-sdks | findstr /B "10." >nul
if errorlevel 1 (
    echo .NET SDK 10 is required to build this mod.
    pause
    exit /b 1
)

dotnet build "Source\Ad2mod\Ad2mod.csproj" --configuration Release --nologo
if errorlevel 1 (
    echo Build failed. See the errors above.
    pause
    exit /b 1
)

echo Build completed. Output: 1.7\Assemblies\Ad2mod.dll
pause
