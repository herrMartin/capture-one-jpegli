param([string]$Cache, [string]$CaptureOne = 'C:\Program Files\Capture One\Capture One')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("/r:$fw\WPF\PresentationCore.dll","/r:$fw\WPF\WindowsBase.dll","/r:$fw\System.Core.dll","/r:$fw\System.dll","/r:$fw\System.Xaml.dll","/r:$fw\Microsoft.VisualBasic.dll")
$assembly=Join-Path $CaptureOne 'PluginHost\PhaseOne.Plugin.dll'
$common=@('/nologo','/optimize+','/codepage:65001','/platform:anycpu')+$refs
if(!(Test-Path $assembly)){throw 'Build requires PhaseOne.Plugin.dll from a local Capture One installation.'}
if(!$Cache){$Cache=Join-Path $PSScriptRoot 'cache'}
New-Item $Cache -ItemType Directory -Force | Out-Null
$build=Join-Path $PSScriptRoot ('build-'+[guid]::NewGuid().ToString('N'))
$app="$build\files\C1JPEGli"
$plugin="$build\files\CaptureOne\Plugins\local.c1jpegli"
$recipes="$build\files\CaptureOne\Recipes165"
New-Item $app,$plugin,$recipes -ItemType Directory -Force | Out-Null
function Get-Dependency($url,$filename,$hash){
    $path=Join-Path $Cache $filename
    if(!(Test-Path $path)){Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path -UserAgent 'curl/8.13.0'}
    if((Get-FileHash $path).Hash -ne $hash){throw "Unexpected SHA256 for $filename"}
    return $path
}
$jxl=Get-Dependency 'https://github.com/libjxl/libjxl/releases/download/v0.11.2/jxl-x64-windows-static.zip' jxl.zip '97dc815bdd99ba243d8502050357342cf649251a5df069f8c3daee6828cbe0ce'
$exif=Get-Dependency 'https://downloads.sourceforge.net/project/exiftool/exiftool-13.69_64.zip' exiftool-13.69_64.zip '76a88a7bc13b0235b2d01f633cfb7964536ea9fe0dbafc2382a382b7d52d1c04'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($jxl,"$build\jxl")
[IO.Compression.ZipFile]::ExtractToDirectory($exif,"$build\meta")
Copy-Item "$build\jxl\bin\cjpegli.exe","$build\jxl\bin\LICENSE*" -Destination $app
Copy-Item "$build\meta\exiftool-13.69_64" -Destination "$app\ExifTool" -Recurse
Rename-Item -LiteralPath "$app\ExifTool\exiftool(-k).exe" -NewName exiftool.exe
Copy-Item manifest.xml,..\Icon.png -Destination $plugin
Copy-Item Recipe.xml -Destination "$recipes\JPEGli – sRGB.xml"
& "$fw\csc.exe" @common /t:library "/r:$assembly" "/out:$plugin\C1JPEGli.dll" Core.cs Plugin.cs
if($LASTEXITCODE){throw 'Plugin'}
$ui=@('/t:winexe','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/win32icon:JPEGli.ico','/resource:..\Icon.png,Logo.png')
& "$fw\csc.exe" @common @ui "/out:$app\JPEGli.exe" Core.cs Desktop.cs
if($LASTEXITCODE){throw 'App'}
[IO.Compression.ZipFile]::CreateFromDirectory("$build\files","$build\payload.zip")
& "$fw\csc.exe" @common @ui /r:Microsoft.CSharp.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/resource:$build\payload.zip,payload.zip" /out:JPEGli-Setup-Windows.exe Setup.cs
if($LASTEXITCODE){throw 'Installer'}
Get-FileHash JPEGli-Setup-Windows.exe

