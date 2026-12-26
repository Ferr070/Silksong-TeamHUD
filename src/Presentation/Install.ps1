param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GamePath).Path
if(!(Test-Path -LiteralPath "$game\Hollow Knight Silksong.exe")){throw 'Select the folder containing Hollow Knight Silksong.exe'}
if(Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue){throw 'Close Silksong normally before installing. No process was closed.'}
$manifest=Get-Content -LiteralPath "$PSScriptRoot\manifest.json" -Raw | ConvertFrom-Json
$plugins=Join-Path $game 'BepInEx\plugins\SSMP'
foreach($baseline in $manifest.inputs){
 $path=Join-Path $game $baseline.path
 if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $baseline.sha256){throw "Unsupported baseline: $($baseline.path). This package requires the tested SSMP 0.5.25 / game 1.0.30000. No upstream update was attempted."}
}
foreach($file in $manifest.payload){
 if((Split-Path -Leaf $file.name) -ne $file.name){throw 'Invalid payload filename'}
 $path=Join-Path $PSScriptRoot $file.name
 if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $file.sha256){throw "Package integrity failure: $($file.name)"}
}
$backup=Join-Path $game ('.HCPresentationBackups\'+(Get-Date -Format yyyyMMddTHHmmssfff))
New-Item -ItemType Directory -Path "$backup\previous" -Force | Out-Null
$previous=@()
foreach($file in $manifest.payload){
 $path=Join-Path $plugins $file.name
 if(Test-Path -LiteralPath $path){
  Copy-Item -LiteralPath $path -Destination "$backup\previous"
  $hash=(Get-FileHash -LiteralPath $path).Hash
  if($hash -ne (Get-FileHash -LiteralPath "$backup\previous\$($file.name)").Hash){throw 'Backup verification failed'}
  $previous+=@{name=$file.name;sha256=$hash}
 }
}
$config=Join-Path $game 'BepInEx\config\local.hc.silksong.presentation.cfg'
if(Test-Path -LiteralPath $config){Copy-Item -LiteralPath $config -Destination "$backup\presentation-settings.cfg"}
@{game=$game;version=$manifest.version;previous=$previous;installed=$manifest.payload} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$backup\receipt.json" -Encoding UTF8
foreach($file in $manifest.payload){
 Copy-Item -LiteralPath "$PSScriptRoot\$($file.name)" -Destination $plugins -Force
 if((Get-FileHash -LiteralPath "$plugins\$($file.name)").Hash -ne $file.sha256){throw 'Installed payload verification failed'}
}
Write-Output "Installed presentation $($manifest.version); SSMP unchanged. Backup: $backup"
Write-Output "Both players need this addon. Settings: Options > Teammate HUD."
