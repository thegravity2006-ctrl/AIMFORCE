@echo off
setlocal
pushd "%~dp0" || exit /b 1
rem A local Blender export takes precedence over the packaged mesh.
if exist "operator.bin" (
    popd
    exit /b 0
)
powershell.exe -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $dir=(Get-Location).Path; $tmp=Join-Path $dir ([Guid]::NewGuid().ToString('N')+'.tmp'); Add-Type -AssemblyName System.IO.Compression.FileSystem; $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $dir 'operator.bin.zip')); try { $entry=$zip.GetEntry('operator.bin'); if(!$entry -or $entry.Length -ne 52633280){throw 'Invalid operator mesh archive'}; [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$tmp); $sha=[Security.Cryptography.SHA256]::Create(); $stream=[IO.File]::OpenRead($tmp); try { $hash=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','') } finally { $stream.Dispose(); $sha.Dispose() }; if($hash -ne '358642F05B54F92C638FCA8639F41BE5B53B85E22309B6B457EB6D0FEB6D4DBC'){throw 'Operator mesh checksum mismatch'}; [IO.File]::Move($tmp,(Join-Path $dir 'operator.bin')) } finally { $zip.Dispose(); if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp} }"
set "result=%errorlevel%"
popd
exit /b %result%
