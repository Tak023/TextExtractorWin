@echo off
setlocal

echo ========================================
echo TextExtractor for Windows - Build Script
echo ========================================
echo.

:: Check for .NET SDK
where dotnet >nul 2>&1
if %ERRORLEVEL% neq 0 (
    echo ERROR: .NET SDK not found. Please install .NET 8 SDK from https://dotnet.microsoft.com/download
    exit /b 1
)

:: Kill running app if needed
tasklist /FI "IMAGENAME eq TextExtractorWin.exe" 2>nul | find /I "TextExtractorWin.exe" >nul
if %ERRORLEVEL% equ 0 (
    echo Stopping running TextExtractor...
    taskkill /IM TextExtractorWin.exe /F >nul 2>&1
    timeout /t 2 /nobreak >nul
)

:: Get script directory
set "SCRIPT_DIR=%~dp0"
cd /d "%SCRIPT_DIR%"

:: Restore packages
echo Restoring NuGet packages...
dotnet restore
if %ERRORLEVEL% neq 0 (
    echo ERROR: Package restore failed
    exit /b 1
)
echo.

:: Build Release
echo Building Release configuration (x64)...
dotnet build -c Release -p:Platform=x64
if %ERRORLEVEL% neq 0 (
    echo ERROR: Build failed
    exit /b 1
)
echo.

:: Publish self-contained
echo Publishing self-contained application...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:Platform=x64
if %ERRORLEVEL% neq 0 (
    echo ERROR: Publish failed
    exit /b 1
)
echo.

:: Copy to dist folder
set "OUTPUT_DIR=%SCRIPT_DIR%bin\x64\Release\net8.0-windows10.0.26100.0\win-x64\publish"
set "DIST_DIR=%SCRIPT_DIR%dist"
if exist "%OUTPUT_DIR%\TextExtractorWin.exe" (
    echo Copying to dist folder...
    if not exist "%DIST_DIR%" mkdir "%DIST_DIR%"
    xcopy /E /Y /Q "%OUTPUT_DIR%\*" "%DIST_DIR%\" >nul
    if %ERRORLEVEL% neq 0 (
        echo ERROR: Failed to copy files to dist. Is the app still running?
        pause
        exit /b 1
    )
    echo.
    echo ========================================
    echo BUILD SUCCESSFUL!
    echo ========================================
    echo.
    echo Output location:
    echo   %DIST_DIR%
    echo.
) else (
    echo WARNING: Could not find published executable. Check build output.
)

pause
endlocal
