param([string]$GameRoot='E:\Games\Hollow Knight Silksong\Hollow Knight Silksong')
$ErrorActionPreference='Stop'
dotnet build "$PSScriptRoot\Presentation.csproj" -c Release "-p:GameRoot=$GameRoot"
if($LASTEXITCODE){throw 'Build failed'}
