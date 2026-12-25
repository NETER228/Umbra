param(
    [string]$Output = (Join-Path $PSScriptRoot '..\Umbra.exe'),
    [switch]$Console,
    [switch]$KeepShaders
)
. (Join-Path $PSScriptRoot 'Build\Common.ps1')
Push-Location $src
try {
    $bin = Join-Path $env:TEMP 'Umbra.LocalBuild.2'
    [void][IO.Directory]::CreateDirectory($bin)
    if (!$KeepShaders -or !(Test-Path -LiteralPath "$bin\vs.cso")) {
        Invoke-UmbraCompiler @('/target:exe',"/out:$bin\Forge.exe",'Build\Forge.cs')
        & "$bin\Forge.exe" $bin
        if ($LASTEXITCODE -ne 0) {throw 'HLSL build failed'}
    }
    $params = @("/out:$Output","/win32manifest:Umbra.manifest","/win32icon:$bin\Umbra.ico")
    if ($Console) { $params += '/target:exe'; $params += '/define:DIAGNOSTICS' } else { $params += '/target:winexe' }
    $params += "/resource:$bin\Umbra.ico,AppIcon"
    $params += "/resource:$bin\vs.cso,vs"
    $params += "/resource:$bin\Fabric.vs.cso,Fabric.vs"
    $params += "/resource:$bin\Fabric.ps.cso,Fabric.ps"
    foreach ($scene in Get-ChildItem 'Art\*.scene') {
        $name = $scene.BaseName
        $params += "/resource:$bin\$name.cso,$name"
        if ((Get-Content -Raw -LiteralPath $scene.FullName).Contains('float4 bake(')) {
            $params += "/resource:$bin\$name.bake.cso,$name.bake"
        }
    }
    $params += (Get-ChildItem '*.cs' | ForEach-Object {$_.FullName})
    Invoke-UmbraCompiler $params
    Write-Output "Built $Output"
} finally { Pop-Location }
