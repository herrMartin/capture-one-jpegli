# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference='Stop'
$src=$PSScriptRoot
$build=Get-ChildItem "$src\build-*" -Directory | Where-Object {Test-Path "$($_.FullName)\payload.zip"} | Sort-Object CreationTime -Descending | Select-Object -First 1
if(!$build){throw 'Run build.ps1 first'}
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$check=New-Item -ItemType Directory -Path "$src\build-qa-$([guid]::NewGuid().ToString('N').Substring(0,8))"
Push-Location $check.FullName
try{
    $app=Join-Path $check.FullName 'C1JPEGli'
    Copy-Item "$($build.FullName)\files\C1JPEGli" $app -Recurse
    Copy-Item 'C:\Program Files\Capture One\Capture One\PluginHost\PhaseOne.Plugin.dll' .
    (Get-Content "$src\Core.cs" -Raw -Encoding utf8).Replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"C1JPEGli")','@"'+$app+'"') | Set-Content TestCore.cs -Encoding utf8
    & "$fw\csc.exe" /nologo /optimize+ /codepage:65001 /platform:x64 /out:PrecisionTests.exe /r:PhaseOne.Plugin.dll /r:System.Xaml.dll "/r:$fw\Microsoft.VisualBasic.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" TestCore.cs "$src\PrecisionTests.cs" "$src\Plugin.cs" "$src\Lang.cs" "$src\WebP.cs" "$src\Lanczos.cs"
    if($LASTEXITCODE){throw 'Test compilation failed'}
    & .\PrecisionTests.exe
    if($LASTEXITCODE){throw 'Precision test failed'}
}finally{Pop-Location}
