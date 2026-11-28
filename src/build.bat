@echo off
chcp 65001 >nul
where dotnet >nul 2>nul || (echo .NET SDK 8 غير مثبت. حمّله من https://dotnet.microsoft.com/download/dotnet/8.0 & pause & exit /b 1)
dotnet publish "%~dp0GridLauncher.csproj" -c Release -o "%~dp0..\dist"
echo.
echo تم: dist\GridLauncher.exe
pause
