$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $root
$dotnet = Join-Path $repo 'artifacts\tooling\dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "Portable .NET SDK not found at $dotnet. Use an installed .NET 8 SDK if necessary."
}

& $dotnet build (Join-Path $root 'src\WinImeNext.TsfHost\WinImeNext.TsfHost.csproj') --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
