param([string]$GameRoot='E:\Games\Hollow Knight Silksong\Hollow Knight Silksong',[string]$ExpectedSsmpHash='1F9969F909BE4BD1B6FA54E1F8C2387C8589D24B89B90AB7E7D9F74ECE315C45')
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$game=$GameRoot
Add-Type -Path "$game\BepInEx\core\Mono.Cecil.dll"
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$project\bin\Release\netstandard2.1\SilksongCoop.Presentation.dll")
function AllTypes($types){foreach($t in $types){$t;AllTypes $t.NestedTypes}}
$violations=@()
foreach($t in (AllTypes $a.MainModule.Types)){
 foreach($m in $t.Methods){
  if(!$m.HasBody){continue}
  foreach($i in $m.Body.Instructions){
   if($i.OpCode.Name -in @('stfld','stsfld') -and $i.Operand.DeclaringType.FullName -in @('PlayerData','HeroController','GameManager')){$violations+="$m writes $($i.Operand)"}
   if($i.OpCode.Name -in @('call','callvirt') -and $i.Operand.DeclaringType.FullName -eq 'UnityEngine.Object' -and $i.Operand.Name -eq 'Instantiate'){$violations+='Native object cloning'}
   if($i.OpCode.Name -in @('call','callvirt') -and $i.Operand.Name -eq 'SendChunkData'){$violations+='Unsupported >64KiB-only chunk API for bounded visual updates'}
  }
 }
}
if($violations){throw ($violations -join "`n")}
if((Get-FileHash -LiteralPath "$game\BepInEx\plugins\SSMP\SSMP.dll").Hash -ne $ExpectedSsmpHash){throw 'SSMP baseline changed'}
'PASS compiled addon contains no PlayerData/HeroController/GameManager field writes or native Instantiate calls'
'PASS tested SSMP binary unchanged'
