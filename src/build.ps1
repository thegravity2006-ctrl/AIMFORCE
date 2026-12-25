$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & .\prepare-assets.cmd
    if ($LASTEXITCODE -ne 0) { throw "Asset preparation failed." }
    $sdk = (dotnet --list-sdks | Select-Object -Last 1)
    if ($sdk -notmatch '^(\S+) \[(.*)\]') { throw 'Install .NET SDK 7 or newer for the C# compiler.' }
    $compiler = Join-Path $Matches[2] ($Matches[1] + '\Roslyn\bincore\csc.dll')
    $lib = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $refs = @('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms') | ForEach-Object { '/r:' + $lib + '\' + $_ + '.dll' }
    $files = Get-ChildItem -Filter *.cs | Select-Object -ExpandProperty FullName
    $icon = @()
    if (Test-Path 'aim.ico') { $icon = @('/win32icon:aim.ico') }
    dotnet $compiler /nologo /noconfig /nostdlib+ /unsafe+ /optimize+ /platform:x64 /target:winexe /codepage:65001 /langversion:latest /out:..\AimForge.exe /resource:harbor.png,harbor /resource:world.hlsl,shader /resource:meshes.bin,meshes /resource:operator.bin,operator @icon @refs @files
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    Get-Item ..\AimForge.exe | Select-Object FullName, Length
} finally { Pop-Location }

