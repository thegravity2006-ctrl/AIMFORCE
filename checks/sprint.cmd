@echo off
setlocal
pushd "%~dp0..\src"
call ".\prepare-assets.cmd"
if errorlevel 1 (
  popd
  exit /b 1
)
set "lib=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "sdk="
for /f "tokens=1,2 delims=[]" %%a in ('dotnet --list-sdks') do for /f "tokens=1" %%v in ("%%a") do set "sdk=%%b\%%v"
if not exist "%sdk%\Roslyn\bincore\csc.dll" (
  echo Please install .NET SDK 7 or newer for the C# compiler.
  popd
  exit /b 1
)
dotnet "%sdk%\Roslyn\bincore\csc.dll" /nologo /noconfig /nostdlib+ /unsafe+ /optimize+ /platform:x64 /target:exe /main:Forge.SprintSamples /codepage:65001 /langversion:latest /out:..\checks\SprintSamples.exe /win32icon:aim.ico /resource:harbor.png,harbor /resource:world.hlsl,shader /resource:meshes.bin,meshes /resource:operator.bin,operator /r:"%lib%\mscorlib.dll" /r:"%lib%\System.dll" /r:"%lib%\System.Core.dll" /r:"%lib%\System.Drawing.dll" /r:"%lib%\System.Windows.Forms.dll" *.cs ..\checks\SprintSamples.cs
set "result=%errorlevel%"
popd
exit /b %result%


