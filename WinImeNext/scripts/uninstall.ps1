[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Low')]
param(
    [string]$PackageDirectory = '',
    [switch]$RemoveDecadeData
)

$ErrorActionPreference = 'Stop'
if (-not $PackageDirectory) { $PackageDirectory = Split-Path -Parent $PSScriptRoot }
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
$registry = $null
foreach ($view in @('Registry64', 'Registry32')) {
    try {
        $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
            [Microsoft.Win32.RegistryHive]::LocalMachine,
            [Microsoft.Win32.RegistryView]::$view)
        try {
            $key = $baseKey.OpenSubKey('SOFTWARE\Rime\Weasel')
            if ($key) {
                try {
                    $registry = [pscustomobject]@{
                        InstallDir = [string]$key.GetValue('InstallDir')
                        WeaselRoot = [string]$key.GetValue('WeaselRoot')
                    }
                } finally { $key.Dispose() }
            }
        } finally { $baseKey.Dispose() }
    } catch {}
    if ($registry) { break }
}
$installRoot = if ($registry) { $registry.InstallDir } else { $null }
$weaselInstall = if ($registry -and $registry.WeaselRoot) {
    $registry.WeaselRoot
} elseif ($installRoot) {
    Join-Path $installRoot 'weasel-0.18.0'
} else { $null }
$uninstaller = if ($weaselInstall) { Join-Path $weaselInstall 'uninstall.exe' } else { $null }
$appDirectory = Join-Path $env:LOCALAPPDATA 'DecadeIME'
$desktopEntry = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) '十年输入法.exe'
$rimeUser = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Rime'
$settings = Join-Path $rimeUser 'weasel.custom.yaml'

$plan = @(
    'Stop the Weasel server and run the official Weasel uninstaller, which removes its TSF registration and program files.',
    "Remove $desktopEntry and $appDirectory.",
    "Keep $rimeUser, including user dictionaries, schemes, clipboard data and weasel.custom.yaml."
)
if ($RemoveDecadeData) {
    $plan += "Also remove $settings and 十年输入法 clipboard memory. Other Rime user data is still kept."
}
$plan | ForEach-Object { Write-Host "PLAN: $_" }
if (-not $PSCmdlet.ShouldProcess('this Windows workstation', 'Uninstall Weasel and 十年输入法')) {
    Write-Host 'No changes were made.'
    return
}
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Uninstallation requires an elevated PowerShell session.'
}

Get-Process -Name 'WeaselServer' -ErrorAction SilentlyContinue | ForEach-Object {
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
}
if ($uninstaller -and (Test-Path -LiteralPath $uninstaller -PathType Leaf)) {
    $process = Start-Process -FilePath $uninstaller -ArgumentList '/S' -PassThru
    if (-not $process.WaitForExit(180000)) {
        throw 'Weasel uninstaller did not exit within 180 seconds.'
    }
    if ($process.ExitCode -ne 0) { throw "Weasel uninstaller exited with $($process.ExitCode)" }
}
if (Test-Path -LiteralPath $desktopEntry -PathType Leaf) {
    Remove-Item -LiteralPath $desktopEntry -Force
}
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path -LiteralPath $runKey) {
    Remove-ItemProperty -LiteralPath $runKey -Name 'DecadeIME.ModeOverlay' -ErrorAction SilentlyContinue
}
$modeState = Join-Path $rimeUser 'decade-ime-mode-state.txt'
if (Test-Path -LiteralPath $modeState -PathType Leaf) {
    Remove-Item -LiteralPath $modeState -Force
}
$installedExe = Join-Path $appDirectory '十年输入法.exe'
foreach ($candidate in @($installedExe, $desktopEntry)) {
    $matching = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -ieq $candidate })
    foreach ($item in $matching) {
        Stop-Process -Id $item.ProcessId -Force -ErrorAction SilentlyContinue
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while ($matching.Count -gt 0 -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 100
        $matching = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
            Where-Object { $_.ExecutablePath -ieq $candidate })
    }
}
if (Test-Path -LiteralPath $appDirectory -PathType Container) {
    Remove-Item -LiteralPath $appDirectory -Recurse -Force
}
if ($RemoveDecadeData) {
    if (Test-Path -LiteralPath $settings -PathType Leaf) {
        Remove-Item -LiteralPath $settings -Force
    }
    $clipboard = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'WinImeNext\clipboard-memory.dat'
    if (Test-Path -LiteralPath $clipboard -PathType Leaf) {
        Remove-Item -LiteralPath $clipboard -Force
    }
}
Write-Host 'Uninstall complete. Rime user data was kept.'
