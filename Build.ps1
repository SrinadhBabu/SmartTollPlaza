param([string]$Managed)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$m="D:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed"
if($Managed){$m=$Managed}
if(!(Test-Path "$m\Game.dll")){$m="C:\Program Files (x86)\Steam\steamapps\common\Cities Skylines II\Cities2_Data\Managed"}
if(!(Test-Path "$m\Game.dll")){throw "Missing game assemblies. Specify -Managed with the Cities2_Data\Managed directory."}
New-Item Package -ItemType Directory -Force | Out-Null
Add-Type -Path "$PSHOME\Microsoft.CodeAnalysis.dll","$PSHOME\Microsoft.CodeAnalysis.CSharp.dll"
$r=[Microsoft.CodeAnalysis.MetadataReference[]]@(Get-ChildItem $m -Filter *.dll |Where-Object BaseName -Match '^(Game|System|System.Core|netstandard|mscorlib|UnityEngine.*|Unity.Entities|Unity.Collections|Unity.Mathematics|Unity.Burst|Unity.RenderPipelines.*|Colossal.*)$'|ForEach-Object {[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)})
$t=[Microsoft.CodeAnalysis.SyntaxTree[]]@('Traffic.cs','Ledger.cs','System.cs','Plaza.cs','Network.cs'|ForEach-Object {[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText((Join-Path $PWD $_)))})
$o=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('SmartTollPlaza',$t,$r,$o)
$b=[IO.MemoryStream]::new()
if(!("Surfaces" -as [type])){Add-Type -Path "$PWD\Surfaces.cs"}
$assets=[Microsoft.CodeAnalysis.ResourceDescription[]]@(foreach($name in "StandingSeam","CastConcrete"){
 $file="$PWD\$name.bc1"
 if(!(Test-Path $file) -or (Get-Item $file).LastWriteTime -lt (Get-Item Surfaces.cs).LastWriteTime){[Surfaces]::Bake($file,($name -eq "StandingSeam"))}
 if((Get-Item $file).Length -ne 11184824){throw "Incomplete texture $name"}
 [Microsoft.CodeAnalysis.ResourceDescription]::new($name,[Surfaces]::Reader($file),$true)
})
$e=$c.Emit($b,$null,$null,$null,$assets)
$e.Diagnostics|Where-Object Severity -ne Hidden|ForEach-Object {$_.ToString()}
if(!$e.Success){throw 'Build failed'}
[IO.File]::WriteAllBytes("$PWD\Package\SmartTollPlaza.dll",$b.ToArray())
$b.Dispose()





