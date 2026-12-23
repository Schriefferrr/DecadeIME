[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)]
    [string]$ServerPath
)

$ErrorActionPreference = 'Stop'
$originalHash = 'EED64F58B5D194C0154AA5D1D1F303C01B35711E7CA990FF3F64DCEC23E1DE07'
$expectedPatchedHash = '54DC3C61E25F801CFCAFC82AE511FAEC3B62B2C7841962F1AA43BE76840E98A9'
$offset = 0x185B18
$oldBytes = [Text.Encoding]::Unicode.GetBytes('小狼毫') + [byte]0
$newBytes = [Text.Encoding]::Unicode.GetBytes('十年') + [byte]0 + [byte]0

if (-not (Test-Path -LiteralPath $ServerPath -PathType Leaf)) {
    throw "Weasel server not found: $ServerPath"
}
$resolved = (Resolve-Path -LiteralPath $ServerPath).Path
$hash = (Get-FileHash -LiteralPath $resolved -Algorithm SHA256).Hash
if ($hash -eq $expectedPatchedHash) {
    Write-Host "weasel-server-brand=already-patched sha256=$hash"
    return
}
if ($hash -ne $originalHash) {
    throw "Unsupported WeaselServer.exe version. expected=$originalHash actual=$hash"
}

$bytes = [IO.File]::ReadAllBytes($resolved)
if ($bytes.Length -le $offset + $oldBytes.Length) {
    throw 'WeaselServer.exe is shorter than the expected tooltip string offset.'
}
for ($index = 0; $index -lt $oldBytes.Length; $index++) {
    if ($bytes[$offset + $index] -ne $oldBytes[$index]) {
        throw "Unexpected bytes at WeaselServer.exe offset 0x$($offset.ToString('X'))+$index"
    }
}
if (-not $PSCmdlet.ShouldProcess($resolved, 'Brand Weasel tooltip text as 十年')) {
    return
}

$backup = $resolved + '.decadeime-original'
if (-not (Test-Path -LiteralPath $backup -PathType Leaf)) {
    Copy-Item -LiteralPath $resolved -Destination $backup
}
if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $originalHash) {
    throw "Backup verification failed: $backup"
}
for ($index = 0; $index -lt $newBytes.Length; $index++) {
    $bytes[$offset + $index] = $newBytes[$index]
}
$temporary = $resolved + '.decadeime-tmp'
try {
    [IO.File]::WriteAllBytes($temporary, $bytes)
    $readBack = [IO.File]::ReadAllBytes($temporary)
    for ($index = 0; $index -lt $newBytes.Length; $index++) {
        if ($readBack[$offset + $index] -ne $newBytes[$index]) {
            throw "Patched bytes did not survive read-back at offset 0x$($offset.ToString('X'))+$index"
        }
    }
    $patchedHash = (Get-FileHash -LiteralPath $temporary -Algorithm SHA256).Hash
    if ($patchedHash -ne $expectedPatchedHash) {
        throw "Patched WeaselServer.exe hash mismatch. expected=$expectedPatchedHash actual=$patchedHash"
    }
    if (Get-Process -Name 'WeaselServer' -ErrorAction SilentlyContinue) {
        throw 'Stop WeaselServer before replacing its executable.'
    }
    if (Test-Path -LiteralPath $resolved -PathType Leaf) {
        Remove-Item -LiteralPath $resolved -Force
    }
    [IO.File]::Move($temporary, $resolved)
} finally {
    if (Test-Path -LiteralPath $temporary) {
        Remove-Item -LiteralPath $temporary -Force
    }
}
$finalHash = (Get-FileHash -LiteralPath $resolved -Algorithm SHA256).Hash
if ($finalHash -ne $expectedPatchedHash) {
    throw "Installed WeaselServer.exe hash mismatch. expected=$expectedPatchedHash actual=$finalHash"
}
Write-Host "weasel-server-brand=patched sha256=$finalHash backup=$backup"
