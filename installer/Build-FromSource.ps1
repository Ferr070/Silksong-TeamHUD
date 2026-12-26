param([Parameter(Mandatory=$true)][string]$GamePath,[string]$WorkPath=(Join-Path $PSScriptRoot 'build-source'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force $WorkPath | Out-Null
Expand-Archive -LiteralPath "$PSScriptRoot\source\SSMP-source.zip" -DestinationPath "$WorkPath\SSMP" -Force
Expand-Archive -LiteralPath "$PSScriptRoot\source\Presentation-source.zip" -DestinationPath "$WorkPath\Presentation" -Force
dotnet build "$WorkPath\SSMP\SSMP\SSMP.csproj" -c Release -p:LangVersion=preview -p:RestoreLockedMode=true
if($LASTEXITCODE){throw 'SSMP build failed'}
$ssmp=Join-Path $WorkPath 'SSMP\bin\Release\netstandard2.1\SSMP.dll'
dotnet build "$WorkPath\Presentation\Presentation.csproj" -c Release "-p:GameRoot=$GamePath" "-p:SsmpAssembly=$ssmp" "-p:BepInExRoot=$PSScriptRoot\payload\BepInEx"
if($LASTEXITCODE){throw 'Presentation build failed'}
Write-Output 'Source rebuilt. Build outputs do not automatically replace installed files.'
