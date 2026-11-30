param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$packages=Join-Path $root 'packages'
$names=@('ObjectListView.Official.2.9.1','ILRepack.Lib.MSBuild.Task.2.0.34.2','Microsoft.NETFramework.ReferenceAssemblies.net40.1.0.3','Microsoft.Net.Compilers.Toolset.4.8.0')
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($name in $names) {
    $dest=Join-Path $packages $name
    if(Test-Path $dest){continue}
    $version=($name -split '\.(?=\d)',2)[1]
    $id=$name.Substring(0,$name.Length-$version.Length-1).ToLowerInvariant()
    New-Item -ItemType Directory -Force -Path $packages|Out-Null
    $archive=Join-Path $packages ($name+'.zip')
    Invoke-WebRequest -UseBasicParsing -Uri ('https://api.nuget.org/v3-flatcontainer/'+$id+'/'+$version+'/'+$id+'.'+$version+'.nupkg') -OutFile $archive
    [IO.Compression.ZipFile]::ExtractToDirectory($archive,$dest)
}
$targets=Join-Path $packages 'ILRepack.Lib.MSBuild.Task.2.0.34.2/build/ILRepack.Lib.MSBuild.Task.targets'
$xml=[IO.File]::ReadAllText($targets).Replace('<Project>','<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">')
[IO.File]::WriteAllText($targets,$xml)
$msbuild=Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/MSBuild.exe'
$refs=Join-Path $packages 'Microsoft.NETFramework.ReferenceAssemblies.net40.1.0.3/build/'
$compiler=Join-Path $packages 'Microsoft.Net.Compilers.Toolset.4.8.0/tasks/net472/'
& $msbuild (Join-Path $root 'App/PDFPatcher.csproj') /t:Rebuild /nologo /v:minimal "/p:Configuration=$Configuration" /p:Platform=x86 /p:BuildProjectReferences=false /p:SignAssembly=false /p:GenerateSerializationAssemblies=Off "/p:TargetFrameworkRootPath=$refs" "/p:CscToolPath=$compiler"
if($LASTEXITCODE -ne 0){throw "MSBuild failed: $LASTEXITCODE"}
Write-Output (Join-Path $root "bin/$Configuration/PDFPatcher.exe")
