param()

$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'install.ps1'
$package = $PSScriptRoot
$logDirectory = Join-Path $env:LOCALAPPDATA 'DecadeIME\logs'
$logPath = Join-Path $logDirectory 'install.log'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null

$escapedScript = $script.Replace("'", "''")
$escapedPackage = $package.Replace("'", "''")
$escapedLog = $logPath.Replace("'", "''")
$command = "try { & '$escapedScript' -PackageDirectory '$escapedPackage' -LogPath '$escapedLog'; exit `$LASTEXITCODE } catch { `$_ | Out-String | Add-Content -LiteralPath '$escapedLog'; exit 1 }"
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
$process = Start-Process -FilePath 'powershell.exe' -Verb RunAs `
    -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encoded) `
    -WindowStyle Normal -PassThru
$process.WaitForExit()
if (Test-Path -LiteralPath $logPath) {
    Write-Host "log=$logPath"
}
exit $process.ExitCode
