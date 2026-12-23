param([Parameter(Mandatory = $true)][string]$OutputPath)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw "Windows .NET Framework C# compiler not found: $compiler"
}
$source = Join-Path $PSScriptRoot 'Launcher.cs'
$icon = Join-Path (Split-Path -Parent $PSScriptRoot) 'WinImeNext.Settings\Assets\ten-years.ico'
& $compiler /nologo /target:winexe /optimize+ /win32icon:$icon `
    /reference:System.Windows.Forms.dll /out:$OutputPath $source
if ($LASTEXITCODE -ne 0) {
    throw "Launcher compilation failed with $LASTEXITCODE"
}
