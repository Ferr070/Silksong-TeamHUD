param([Parameter(Mandatory=$true)][string]$GamePath,[string]$PreviousGamePath,[switch]$SkipSaveBackup)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GamePath).Path.TrimEnd('\')
$exe=Join-Path $game 'Hollow Knight Silksong.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Choose the folder containing Hollow Knight Silksong.exe'}
foreach($process in (Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)){if($process.Path -eq $exe){throw 'Close the target game normally before installation'}}
$manifest=Get-Content -LiteralPath "$PSScriptRoot\manifest.json" -Raw | ConvertFrom-Json
function Target([string]$relative){
 if($relative -match '(^[\\/]|:|(^|[\\/])\.\.([\\/]|$))'){throw 'Invalid relative path'}
 $path=[IO.Path]::GetFullPath((Join-Path $game $relative))
 if(!$path.StartsWith($game+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Path escapes game folder'}
 return $path
}
foreach($file in $manifest.payload){
 if($file.path -notmatch '^(BepInEx[\\/]core[\\/][^\\/]+\.dll|BepInEx[\\/]plugins[\\/]SSMP[\\/][^\\/]+\.(dll|pdb)|winhttp\.dll|doorstop_config\.ini|\.doorstop_version)$'){throw 'Unexpected payload path'}
 $source=Join-Path "$PSScriptRoot\payload" $file.path
 if(!(Test-Path -LiteralPath $source) -or (Get-FileHash -LiteralPath $source).Hash -ne $file.sha256){throw "Package integrity failure: $($file.path)"}
 $path=Target $file.path
 if($file.kind -eq 'loader' -and (Test-Path -LiteralPath $path) -and (Get-FileHash -LiteralPath $path).Hash -ne $file.sha256){throw "A different loader is already installed: $($file.path). It was left unchanged."}
}
& (Join-Path $PSScriptRoot 'Validate-Game.ps1') -GamePath $game -PackagePath $PSScriptRoot
$pluginRoot=Join-Path $game 'BepInEx\plugins'
if(Test-Path -LiteralPath $pluginRoot){
 foreach($duplicate in (Get-ChildItem -LiteralPath $pluginRoot -Recurse -File | Where-Object Name -in @('SSMP.dll','SilksongCoop.Presentation.dll'))){
  if($duplicate.DirectoryName -ne (Join-Path $pluginRoot 'SSMP')){throw "Duplicate mod outside the supported SSMP folder: $($duplicate.FullName)"}
 }
}
$backup=Join-Path $game ('.HCCoopBackups\'+(Get-Date -Format yyyyMMddTHHmmssfff)+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Force "$backup\previous" | Out-Null
$previous=@();$written=[Collections.Generic.List[string]]::new()
foreach($file in $manifest.payload){
 $path=Target $file.path
 if(Test-Path -LiteralPath $path){
  $saved=Join-Path "$backup\previous" $file.path
  New-Item -ItemType Directory -Force (Split-Path -Parent $saved) | Out-Null
  Copy-Item -LiteralPath $path -Destination $saved
  $hash=(Get-FileHash -LiteralPath $path).Hash
  if((Get-FileHash -LiteralPath $saved).Hash -ne $hash){throw 'Backup verification failed'}
  $previous+=@{path=$file.path;sha256=$hash}
 }
}
# Local-only safety backup. Rollback never overwrites newer campaign progress.
$saveRoot=Join-Path $env:USERPROFILE 'AppData\LocalLow\Team Cherry\Hollow Knight Silksong'
if(!$SkipSaveBackup -and (Test-Path -LiteralPath $saveRoot)){Copy-Item -LiteralPath $saveRoot -Destination "$backup\campaign-backup" -Recurse}
$receipt=@{game=$game;version=$manifest.version;previous=$previous;installed=$manifest.payload;completed=$false}
$receipt | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$backup\receipt.json" -Encoding UTF8
try {
 foreach($file in $manifest.payload){
  $path=Target $file.path
  New-Item -ItemType Directory -Force (Split-Path -Parent $path) | Out-Null
  $written.Add($file.path)
  Copy-Item -LiteralPath (Join-Path "$PSScriptRoot\payload" $file.path) -Destination $path -Force
  if((Get-FileHash -LiteralPath $path).Hash -ne $file.sha256){throw 'Installed payload verification failed'}
 }
 # Existing target preferences win. Import only our addon config, pins and presets;
 # no authentication keys, other mods, save files or loader preferences are copied.
 if($PreviousGamePath){
  $old=(Resolve-Path -LiteralPath $PreviousGamePath).Path
  $config='BepInEx\config\local.hc.silksong.presentation.cfg'
  if((Test-Path -LiteralPath (Join-Path $old $config)) -and !(Test-Path -LiteralPath (Target $config))){
   New-Item -ItemType Directory -Force (Split-Path -Parent (Target $config)) | Out-Null
   Copy-Item -LiteralPath (Join-Path $old $config) -Destination (Target $config)
  }
  $data=Join-Path $old 'BepInEx\config\HC-Presentation'
  if(Test-Path -LiteralPath $data){foreach($file in (Get-ChildItem -LiteralPath $data -File -Filter '*.json')){
   if($file.Name -notmatch '^(display-preset-[0-9]+|pins-slot-[0-9]+)\.json$'){continue}
   $destination=Target ('BepInEx\config\HC-Presentation\'+$file.Name)
   if(!(Test-Path -LiteralPath $destination)){New-Item -ItemType Directory -Force (Split-Path -Parent $destination) | Out-Null;Copy-Item -LiteralPath $file.FullName -Destination $destination}
  }}
 }
 $receipt.completed=$true
 $receipt | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$backup\receipt.json" -Encoding UTF8
}catch{
 $failure=$_
 foreach($relative in $written){
  $path=Target $relative
  $prior=$previous | Where-Object path -eq $relative
  if($prior){Copy-Item -LiteralPath (Join-Path "$backup\previous" $relative) -Destination $path -Force}
  elseif(Test-Path -LiteralPath $path){Move-Item -LiteralPath $path -Destination (Join-Path $backup ('failed-'+[Guid]::NewGuid().ToString('N')))}
 }
 throw $failure
}
Write-Output "Installed HC Sea of Sorrow $($manifest.version): SSMP $($manifest.ssmpVersion) + Presentation $($manifest.presentationVersion)."
Write-Output "Custom settings retained. Backup and receipt: $backup"
Write-Output 'Both players must install this package. Game Options > Teammate HUD.'

