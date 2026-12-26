param([Parameter(Mandatory=$true)][string]$BackupPath)
$ErrorActionPreference='Stop'
$backup=(Resolve-Path -LiteralPath $BackupPath).Path
$receipt=Get-Content -LiteralPath "$backup\receipt.json" -Raw | ConvertFrom-Json
$game=(Resolve-Path -LiteralPath $receipt.game).Path.TrimEnd('\')
if(!(Split-Path -Parent $backup).Equals("$game\.HCCoopBackups",[StringComparison]::OrdinalIgnoreCase)){throw 'Unexpected backup location'}
foreach($process in (Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)){if($process.Path -eq "$game\Hollow Knight Silksong.exe"){throw 'Close the target game normally before rollback'}}
function Target([string]$relative){
 $path=[IO.Path]::GetFullPath((Join-Path $game $relative))
 if($relative -match '(^[\\/]|:|(^|[\\/])\.\.([\\/]|$))' -or !$path.StartsWith($game+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid receipt path'}
 return $path
}
foreach($file in $receipt.installed){$path=Target $file.path;if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $file.sha256){throw "Installed file changed: $($file.path). Inspect before rollback."}}
foreach($file in $receipt.previous){[void](Target $file.path);if((Get-FileHash -LiteralPath (Join-Path "$backup\previous" $file.path)).Hash -ne $file.sha256){throw 'Backup hash mismatch'}}
$retained=Join-Path $backup ('retained-'+(Get-Date -Format yyyyMMddTHHmmssfff))
foreach($file in $receipt.installed){
 $path=Target $file.path;$destination=Join-Path $retained $file.path
 New-Item -ItemType Directory -Force (Split-Path -Parent $destination) | Out-Null
 Move-Item -LiteralPath $path -Destination $destination
}
foreach($file in $receipt.previous){Copy-Item -LiteralPath (Join-Path "$backup\previous" $file.path) -Destination (Target $file.path)}
Write-Output 'Prior loader/mod files restored. Removed payload retained in backup. Current settings and campaign saves retained.'
