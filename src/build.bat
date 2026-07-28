@echo off
setlocal enabledelayedexpansion

:: Find latest .NET Framework 4.x csc.exe
set "csc="
for /f "delims=" %%A in ('dir /b /ad /o-n "%windir%\Microsoft.NET\Framework\v4*" 2^>nul') do (
    if not defined csc set "csc=%windir%\Microsoft.NET\Framework\%%A\csc.exe"
)

if not defined csc (
    echo Error: .NET Framework 4.x C# compiler not found.
    echo Expected at: %windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe
    pause
    exit /b 1
)

"%csc%" /target:winexe /win32manifest:app.manifest /win32icon:icons8-link.ico /resource:github_icon.png /resource:icons8-link-100.png /out:SymLinkGUI.exe /nologo SymLinkGUI.cs
if errorlevel 1 (
    echo Build failed.
    pause
    exit /b 1
)
echo Success: SymLinkGUI.exe created.
