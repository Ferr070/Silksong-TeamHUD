$ErrorActionPreference='Stop'
$game='E:\Games\Hollow Knight Silksong\Hollow Knight Silksong'
if(git -C $PSScriptRoot status --porcelain){throw 'Commit source before packaging'}
$revision=git -C $PSScriptRoot rev-parse HEAD
& "$PSScriptRoot\Build.ps1"
if($LASTEXITCODE){throw 'Build failed'}
$output=Join-Path $PSScriptRoot 'bin\Release\netstandard2.1'
$stage=Join-Path (Split-Path $PSScriptRoot -Parent) ('dist\HC-Presentation-3.2.1-'+(Get-Date -Format yyyyMMddTHHmmssfff))
New-Item -ItemType Directory -Path "$stage\source" -Force | Out-Null
foreach($name in @('SilksongCoop.Presentation.dll','SilksongCoop.Presentation.pdb')){Copy-Item -LiteralPath "$output\$name" -Destination $stage}
foreach($name in @('Install.ps1','Rollback.ps1','README.md','LICENSE')){Copy-Item -LiteralPath "$PSScriptRoot\$name" -Destination $stage}
foreach($relative in (git -C $PSScriptRoot ls-files)){
 $dest=Join-Path "$stage\source" $relative
 New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
 Copy-Item -LiteralPath (Join-Path $PSScriptRoot $relative) -Destination $dest
}
$inputs=@('BepInEx\plugins\SSMP\SSMP.dll','Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll') | ForEach-Object {@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $game $_)).Hash}}
if($inputs[0].sha256 -ne '1F9969F909BE4BD1B6FA54E1F8C2387C8589D24B89B90AB7E7D9F74ECE315C45'){throw 'Wrong multiplayer foundation'}
$payload=@('SilksongCoop.Presentation.dll','SilksongCoop.Presentation.pdb') | ForEach-Object {@{name=$_;sha256=(Get-FileHash -LiteralPath "$stage\$_").Hash}}
@{version='3.2.1';sourceRevision=$revision;inputs=$inputs;payload=$payload} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$stage\manifest.json" -Encoding UTF8
Compress-Archive -Path "$stage\*" -DestinationPath "$stage.zip"
Set-Content -LiteralPath "$PSScriptRoot\latest-package.txt" -Value $stage
Write-Output "Package: $stage.zip"
