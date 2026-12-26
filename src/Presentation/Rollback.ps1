param([Parameter(Mandatory=$true)][string]$BackupPath)
$ErrorActionPreference='Stop'
if(Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue){throw 'Close Silksong normally before rollback'}
$backup=(Resolve-Path -LiteralPath $BackupPath).Path
$r=Get-Content -LiteralPath "$backup\receipt.json" -Raw | ConvertFrom-Json
$game=(Resolve-Path -LiteralPath $r.game).Path
if(!(Split-Path -Parent $backup).Equals("$game\.HCPresentationBackups",[StringComparison]::OrdinalIgnoreCase)){throw 'Unexpected backup path'}
$plugins=Join-Path $game 'BepInEx\plugins\SSMP'
foreach($f in $r.installed){
 if((Split-Path -Leaf $f.name) -ne $f.name){throw 'Invalid payload filename'}
 $path=Join-Path $plugins $f.name
 if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $f.sha256){throw "Installed addon changed: $($f.name). Inspect before rollback."}
}
foreach($f in $r.previous){
 if((Split-Path -Leaf $f.name) -ne $f.name){throw 'Invalid backup filename'}
 if((Get-FileHash -LiteralPath "$backup\previous\$($f.name)").Hash -ne $f.sha256){throw 'Backup hash mismatch'}
}
$retained=Join-Path $backup ('retained-'+(Get-Date -Format yyyyMMddTHHmmssfff))
New-Item -ItemType Directory -Path $retained | Out-Null
foreach($f in $r.installed){Move-Item -LiteralPath "$plugins\$($f.name)" -Destination $retained}
foreach($f in $r.previous){Copy-Item -LiteralPath "$backup\previous\$($f.name)" -Destination $plugins}
Write-Output 'Prior presentation files restored; current files retained in backup. SSMP, settings and saves untouched.'
