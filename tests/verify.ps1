$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
$root=Join-Path $env:LOCALAPPDATA 'Programs\BarsNeoTestOnly'
if(Test-Path $root){throw 'Existing installer test directory. Inspect it before retrying.'}
function Invoke-NeoCheck($File,$Arguments){
 $process=Start-Process -FilePath $File -ArgumentList $Arguments -PassThru -WindowStyle Hidden
 if(!$process.WaitForExit(45000)){throw "Timeout $File"}
 if($process.ExitCode){throw "$File exited with $($process.ExitCode)"}
}
$setup=(Resolve-Path 'build\Bars-Neo-Setup.exe').Path
$run='build/check-'+[guid]::NewGuid().ToString('N').Substring(0,8)
Invoke-NeoCheck $setup '--test'
try{
 Invoke-NeoCheck $setup '--test'
 $installed=Join-Path $root 'BarsNeo.exe'
 if((Get-FileHash $installed).Hash -ne (Get-FileHash build\BarsNeo.exe).Hash){throw 'Payload mismatch'}
 if(!(Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\BarsNeoTestOnly')){throw 'Registration missing'}
 Invoke-NeoCheck $installed "--check $run"
 Get-Content "$run/results.txt"
 $run
}finally{
 Invoke-NeoCheck $setup '--test --remove'
}
if(Test-Path $root){throw 'Uninstall check failed'}
'Installer checks passed'
