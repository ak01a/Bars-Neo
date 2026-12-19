$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$md="$env:windir\System32\WinMetadata"
New-Item -ItemType Directory -Force build | Out-Null
$refs=@('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object {"/r:$fx\WPF\$_.dll"}
$refs+=@('Foundation','Media','Storage','Graphics','Devices') | ForEach-Object {"/r:$md\Windows.$_.winmd"}
$refs+=@('System.Runtime','System.Threading.Tasks','System.Runtime.InteropServices.WindowsRuntime','System.IO','System.Runtime.Extensions','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem') | ForEach-Object {"/r:$fx\$_.dll"}
& "$fx\csc.exe" /nologo /out:build\Icon.exe packaging\Icon.cs
if($LASTEXITCODE){throw 'Icon compilation failed'}
& .\build\Icon.exe
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 /win32icon:build\Neo.ico /out:build\BarsNeo.exe @refs src\*.cs
if($LASTEXITCODE){throw 'App compilation failed'}
if(Test-Path packaging\Setup.cs){
 & "$fx\csc.exe" /nologo /target:winexe /platform:x64 /win32icon:build\Neo.ico /resource:build\BarsNeo.exe,Neo /out:build\Bars-Neo-Setup.exe packaging\Setup.cs
 if($LASTEXITCODE){throw 'Installer compilation failed'}
}
