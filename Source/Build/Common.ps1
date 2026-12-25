$ErrorActionPreference = 'Stop'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = '1'
$src = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Get-ChildItem (Join-Path $env:ProgramFiles 'dotnet\sdk\*\Roslyn\bincore\csc.dll') | Sort-Object -Descending LastWriteTime | Select-Object -First 1 -ExpandProperty FullName
if (!$csc) { throw 'Install a recent .NET SDK for Roslyn. Building is fully offline.' }
function Invoke-UmbraCompiler([string[]]$Params) {
    $refs = 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Xml','System.Security','System.Runtime.Serialization','System.Net.Http' | ForEach-Object { "/reference:$fw\$_.dll" }
    & dotnet $csc /noconfig /nologo /nostdlib /unsafe+ /codepage:65001 /langversion:latest /optimize+ /deterministic+ /platform:x64 /warn:4 @refs @Params
    if ($LASTEXITCODE -ne 0) {throw "C# compilation failed ($LASTEXITCODE)"}
}
