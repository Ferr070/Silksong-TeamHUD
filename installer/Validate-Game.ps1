param([Parameter(Mandatory=$true)][string]$GamePath,[Parameter(Mandatory=$true)][string]$PackagePath)
$ErrorActionPreference='Stop'
$manifest=Get-Content -LiteralPath (Join-Path $PackagePath 'manifest.json') -Raw | ConvertFrom-Json
$exact=$true
foreach($inputFile in $manifest.inputs){
 $path=Join-Path $GamePath $inputFile.path
 if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $inputFile.sha256){$exact=$false;break}
}
if($exact){Write-Output 'Game compatibility passed for the tested 1.1.33339 build.';return}
Add-Type -Path (Join-Path $PackagePath 'payload\BepInEx\core\Mono.Cecil.dll')
$resolver=New-Object Mono.Cecil.DefaultAssemblyResolver
$managed=Join-Path $GamePath 'Hollow Knight Silksong_Data\Managed'
$resolver.AddSearchDirectory($managed)
$resolver.AddSearchDirectory((Join-Path $PackagePath 'payload\BepInEx\core'))
$resolver.AddSearchDirectory((Join-Path $PackagePath 'payload\BepInEx\plugins\SSMP'))
$options=New-Object Mono.Cecil.ReaderParameters
$options.AssemblyResolver=$resolver
$gameAssembly=$null
function Get-NestedTypes($types){foreach($type in $types){$type;Get-NestedTypes $type.NestedTypes}}
try {
 $gameAssembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $managed 'Assembly-CSharp.dll'),$options)
 $version=($gameAssembly.MainModule.GetType('Constants').Fields | Where-Object Name -eq GAME_VERSION).Constant
 if($version -ne '1.1.33502'){throw "Unsupported game build '$version'. This package supports tested 1.1.33339 or API-checked 1.1.33502. No files changed."}
 $missing=New-Object 'System.Collections.Generic.List[string]'
 $checked=0
 foreach($dll in @('SSMP.dll','SilksongCoop.Presentation.dll')){
  $assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PackagePath ('payload\BepInEx\plugins\SSMP\'+$dll)),$options)
  try {
   foreach($type in (Get-NestedTypes $assembly.MainModule.Types)){
    foreach($method in $type.Methods){
     if(!$method.HasBody){continue}
     foreach($instruction in $method.Body.Instructions){
      $member=$instruction.Operand
      if($member -isnot [Mono.Cecil.MemberReference]){continue}
      $owner=if($member -is [Mono.Cecil.TypeReference]){$member}else{$member.DeclaringType}
      if(!$owner -or $owner.Scope.Name -notmatch '^(Assembly-CSharp|PlayMaker|TeamCherry\.|UnityEngine|Unity\.|com\.rlabrecque)'){continue}
      $checked++
      try{if(!$member.Resolve()){$missing.Add($member.FullName)}}catch{$missing.Add($member.FullName)}
     }
    }
   }
  }finally{$assembly.Dispose()}
 }
 if($missing.Count){throw "The installed game is missing required APIs ($($missing.Count) references). First missing member: $($missing[0]). No files changed."}
 Write-Output "Game 1.1.33502 passed $checked native API reference checks. Gameplay on this patch remains unverified."
}finally{
 if($gameAssembly){$gameAssembly.Dispose()}
 $resolver.Dispose()
}
