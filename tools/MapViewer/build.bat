@echo off
rem Builds LKMapViewer.exe with the compiler bundled in .NET Framework 4.x (no Visual Studio needed).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /unsafe /platform:anycpu ^
  /out:"%~dp0LKMapViewer.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%~dp0MapViewer.cs" "%~dp0Formats.cs" "%~dp0Render.cs" "%~dp0Convert.cs" "%~dp0Export.cs" "%~dp0FolderPicker.cs"
if errorlevel 1 (echo BUILD FAILED & exit /b 1)
echo OK: %~dp0LKMapViewer.exe
