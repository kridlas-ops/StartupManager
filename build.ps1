param(
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'StartupManager.csproj'
$outPath = Join-Path $root 'StartupManager.exe'
$publishDir = Join-Path $root 'bin\publish\win-x64'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET SDK (dotnet) was not found.'
}
if (-not (Test-Path -LiteralPath $project)) {
    throw "Project file was not found: $project"
}

if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}
$selfContainedValue = if ($SelfContained) { 'true' } else { 'false' }

& dotnet publish $project -c $Configuration -r win-x64 --self-contained $selfContainedValue `
    -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o $publishDir
if ($LASTEXITCODE -ne 0) {
    throw "Publish failed (exit code $LASTEXITCODE)."
}

$publishedExe = Join-Path $publishDir 'StartupManager.exe'
if (-not (Test-Path -LiteralPath $publishedExe)) {
    throw "Published executable was not found: $publishedExe"
}
try {
    Copy-Item -LiteralPath $publishedExe -Destination $outPath -Force -ErrorAction Stop
}
catch {
    throw "Failed to replace ${outPath}. Close StartupManager.exe and try again. $($_.Exception.Message)"
}
Write-Host "Built: $outPath"
