@echo off
rem Builds LKSpriteViewer.exe with the compiler bundled in .NET Framework 4.x (no Visual Studio needed).
rem The folder dialog (with an address bar) is shared with the map viewer.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu ^
  /out:"%~dp0LKSpriteViewer.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%~dp0SpriteViewer.cs" "%~dp0Atz.cs" "%~dp0Actions.cs" "%~dp0Convert.cs" "%~dp0..\MapViewer\FolderPicker.cs"
if errorlevel 1 (echo BUILD FAILED & exit /b 1)
echo OK: %~dp0LKSpriteViewer.exe
