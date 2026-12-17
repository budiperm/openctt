@echo off
setlocal
set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] Compiler .NET Framework 4.x tidak ditemukan di %CSC%
    exit /b 1
)

if not exist dist mkdir dist

echo Membangun dist\OpenCTT.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:assets\openctt.ico /out:dist\OpenCTT.exe ^
  /reference:System.dll ^
  /reference:System.Core.dll ^
  /reference:System.Data.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Xml.dll ^
  /reference:System.IO.Compression.dll ^
  /reference:System.IO.Compression.FileSystem.dll ^
  src\Models.cs src\FileParsers.cs src\PsychometricEngine.cs src\Exporters.cs src\ChartControls.cs src\MainForm.cs src\Program.cs

if errorlevel 1 (
    echo [FAILED] Build gagal.
    exit /b 1
)

echo [OK] Build berhasil: dist\OpenCTT.exe
endlocal
