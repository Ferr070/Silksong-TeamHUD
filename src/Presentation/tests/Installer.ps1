param([Parameter(Mandatory=$true)][string]$Package)
$ErrorActionPreference='Stop'
$fixture=Join-Path $PSScriptRoot ('fixtures\'+(Get-Date -Format yyyyMMddTHHmmssfff))
$game=Join-Path $fixture 'game'
$manifest=Get-Content -LiteralPath "$Package\manifest.json" -Raw | ConvertFrom-Json
$actual='E:\Games\Hollow Knight Silksong\Hollow Knight Silksong'
New-Item -ItemType Directory -Path $game -Force | Out-Null
Set-Content -LiteralPath "$game\Hollow Knight Silksong.exe" -Value 'fixture only; never launched'
foreach($baseline in $manifest.inputs){
 $dest=Join-Path $game $baseline.path
 New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
 Copy-Item -LiteralPath (Join-Path $actual $baseline.path) -Destination $dest
}
$ssmp=Join-Path $game 'BepInEx\plugins\SSMP'
$baseHash=(Get-FileHash -LiteralPath "$ssmp\SSMP.dll").Hash
& "$Package\Install.ps1" -GamePath $game
$backup=(Get-ChildItem -LiteralPath "$game\.HCPresentationBackups" -Directory | Sort-Object Name | Select-Object -Last 1).FullName
& "$Package\Rollback.ps1" -BackupPath $backup
if(Test-Path -LiteralPath "$ssmp\SilksongCoop.Presentation.dll"){throw 'First-install rollback failed'}
'PASS first-install rollback removes addon reversibly'
Set-Content -LiteralPath "$ssmp\SilksongCoop.Presentation.dll" -Value 'previous addon'
Set-Content -LiteralPath "$ssmp\SilksongCoop.Presentation.pdb" -Value 'previous symbols'
$prior=(Get-FileHash -LiteralPath "$ssmp\SilksongCoop.Presentation.dll").Hash
& "$Package\Install.ps1" -GamePath $game
$backup=(Get-ChildItem -LiteralPath "$game\.HCPresentationBackups" -Directory | Sort-Object Name | Select-Object -Last 1).FullName
& "$Package\Rollback.ps1" -BackupPath $backup
if((Get-FileHash -LiteralPath "$ssmp\SilksongCoop.Presentation.dll").Hash -ne $prior){throw 'Update rollback failed'}
'PASS update rollback restores previous addon bytes'
if((Get-FileHash -LiteralPath "$ssmp\SSMP.dll").Hash -ne $baseHash){throw 'Foundation changed'}
'PASS SSMP untouched by install and rollback'
Set-Content -LiteralPath "$ssmp\SSMP.dll" -Value 'unsupported baseline'
$rejected=$false
try{& "$Package\Install.ps1" -GamePath $game}catch{$rejected=$true}
if(!$rejected -or (Get-FileHash -LiteralPath "$ssmp\SilksongCoop.Presentation.dll").Hash -ne $prior){throw 'Baseline guard failed'}
'PASS unsupported baseline rejected before mutation'
