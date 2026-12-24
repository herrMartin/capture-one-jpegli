# SPDX-License-Identifier: GPL-3.0-only
param([switch]$WithUI)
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
    & "$fw\csc.exe" /nologo /optimize+ /codepage:65001 /platform:x64 /out:PrecisionTests.exe /r:PhaseOne.Plugin.dll /r:System.Xaml.dll "/r:$fw\Microsoft.VisualBasic.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" TestCore.cs "$src\PrecisionTests.cs" "$src\Plugin.cs" "$src\Lang.cs" "$src\WebP.cs" "$src\Lanczos.cs" "$src\DirectCompute.cs" "$src\GpuResize.cs" "/resource:$src\Resize.hlsl,Resize.hlsl"
    if($LASTEXITCODE){throw 'Test compilation failed'}
    & .\PrecisionTests.exe
    if($LASTEXITCODE){throw 'Precision test failed'}
    if($env:JPEGLI_TEST_GPU -eq '1'){
        # Deliberately change the vertical pass in an isolated test resource.
        $shader=(Get-Content "$src\Resize.hlsl" -Raw -Encoding utf8).Replace('outputPixels[p.y*width+p.x] = sum;', 'outputPixels[p.y*width+p.x] = 0;')
        $shader | Set-Content Fault.hlsl -Encoding utf8
        & "$fw\csc.exe" /nologo /optimize+ /codepage:65001 /platform:x64 /out:Fallback.exe /r:System.Xaml.dll "/r:$fw\Microsoft.VisualBasic.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" TestCore.cs "$src\GpuFallbackTests.cs" "$src\Lang.cs" "$src\WebP.cs" "$src\Lanczos.cs" "$src\DirectCompute.cs" "$src\GpuResize.cs" /resource:Fault.hlsl,Resize.hlsl
        if($LASTEXITCODE){throw 'GPU fallback test compilation failed'}
        & .\Fallback.exe
        if($LASTEXITCODE){throw 'GPU fallback test failed'}
    }
    if($WithUI){
        # Keep the UI test's preset, language, and Explorer registration isolated.
        (Get-Content "$src\Lang.cs" -Raw -Encoding utf8).Replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"C1JPEGli","Language.txt")','Path.Combine(Jpegli.Home,"Language.txt")') | Set-Content TestLang.cs -Encoding utf8
        @'
internal static class ShellMenu { public static void UpdateLabel(){} }
internal static class Explorer { public static string[] Read(string[] paths){return paths;} }
'@ | Set-Content TestShell.cs -Encoding utf8
        & "$fw\csc.exe" /nologo /optimize+ /codepage:65001 /platform:x64 /out:ScreenQA.exe /main:Smoke /r:System.Xaml.dll "/r:$fw\Microsoft.VisualBasic.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\WindowsBase.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll "/resource:$src\..\Icon.png,Logo.png" "/resource:$src\Theme.xaml,Theme.xaml" TestCore.cs "$src\Version.cs" "$src\WebP.cs" "$src\Lanczos.cs" "$src\DirectCompute.cs" "$src\GpuResize.cs" "/resource:$src\Resize.hlsl,Resize.hlsl" "$src\Controls.cs" "$src\Desktop.cs" TestShell.cs TestLang.cs "$src\Smoke.cs"
        if($LASTEXITCODE){throw 'UI test compilation failed'}
        & .\ScreenQA.exe
        if($LASTEXITCODE){throw 'UI tests failed'}
    }
}finally{Pop-Location}
