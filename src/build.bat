@echo off
cd /d "%~dp0"
dotnet publish -c Release
if errorlevel 1 exit /b 1
echo.
echo Output: %~dp0bin\Release\net8.0-windows\win-x64\publish\SymLinkGUI.exe