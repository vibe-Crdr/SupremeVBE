@echo off
setlocal EnableExtensions
rem Build SupremeVBE.dll with the C# 5 compiler shipped in .NET Framework.
rem No .NET SDK and no NuGet. Office PIAs are not required.
cd /d "%~dp0.."

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo csc.exe was not found.
  echo Expected %SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
  echo or %SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe
  exit /b 1
)

for %%I in ("%CSC%") do set "FX=%%~dpI"
if not exist "%FX%System.dll" (
  echo Missing "%FX%System.dll"
  exit /b 1
)
if not exist "%FX%System.Drawing.dll" (
  echo Missing "%FX%System.Drawing.dll"
  exit /b 1
)
if not exist "%FX%System.Windows.Forms.dll" (
  echo Missing "%FX%System.Windows.Forms.dll"
  exit /b 1
)

set "OUT=%CD%\bin\csc"
if not exist "%OUT%" mkdir "%OUT%"
set "RSP=%OUT%\csc.rsp"
set "DLL=%OUT%\SupremeVBE.dll"
if exist "%DLL%" del /q "%DLL%"

> "%RSP%" echo /nologo
>>"%RSP%" echo /noconfig
>>"%RSP%" echo /fullpaths
>>"%RSP%" echo /target:library
>>"%RSP%" echo /optimize+
>>"%RSP%" echo /platform:anycpu
>>"%RSP%" echo /highentropyva+
>>"%RSP%" echo /codepage:65001
>>"%RSP%" echo /utf8output
>>"%RSP%" echo /debug:pdbonly
>>"%RSP%" echo /warn:4
>>"%RSP%" echo /out:"%DLL%"
>>"%RSP%" echo /reference:"%FX%System.dll"
>>"%RSP%" echo /reference:"%FX%System.Drawing.dll"
>>"%RSP%" echo /reference:"%FX%System.Windows.Forms.dll"
>>"%RSP%" echo "%CD%\scripts\FrameworkAssemblyInfo.cs"
for /r "%CD%\src\SupremeVBE.AddIn" %%F in (*.cs) do >>"%RSP%" echo "%%F"

echo Compiler: %CSC%
pushd "%OUT%"
"%CSC%" @csc.rsp
set "BUILD_ERROR=%ERRORLEVEL%"
popd
if not "%BUILD_ERROR%"=="0" exit /b %BUILD_ERROR%
if not exist "%DLL%" (
  echo csc.exe did not write "%DLL%"
  exit /b 1
)
echo Built "%DLL%"
exit /b 0
