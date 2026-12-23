[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Low')]
param(
    [string]$PackageDirectory = '',
    [switch]$Force,
    [string]$LogPath = '',
    [switch]$Resume
)

$ErrorActionPreference = 'Stop'
if ($LogPath) {
    $logDirectory = Split-Path -Parent $LogPath
    if ($logDirectory) { New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null }
}
function Write-Stage([string]$Message) {
    $line = "[$([DateTime]::Now.ToString('HH:mm:ss'))] $Message"
    Write-Host $line
    if ($LogPath) {
        try { Add-Content -LiteralPath $LogPath -Value $line -Encoding UTF8 } catch {}
    }
}
Write-Stage 'stage=preflight'
if (-not $PackageDirectory) { $PackageDirectory = Split-Path -Parent $PSScriptRoot }
function Get-WeaselRegistry {
    foreach ($view in @('Registry64', 'Registry32')) {
        try {
            $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
                [Microsoft.Win32.RegistryHive]::LocalMachine,
                [Microsoft.Win32.RegistryView]::$view)
            try {
                $key = $baseKey.OpenSubKey('SOFTWARE\Rime\Weasel')
                if ($key) {
                    try {
                        return [pscustomobject]@{
                            InstallDir = [string]$key.GetValue('InstallDir')
                            WeaselRoot = [string]$key.GetValue('WeaselRoot')
                            View = $view
                        }
                    } finally {
                        $key.Dispose()
                    }
                }
            } finally {
                $baseKey.Dispose()
            }
        } catch {}
    }
    return $null
}
function Repair-WeaselUserRoot([string]$ExpectedRoot) {
    if (-not $ExpectedRoot -or -not (Test-Path -LiteralPath $ExpectedRoot -PathType Container)) {
        return $false
    }
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('SOFTWARE\Rime\Weasel')
    if (-not $key) { return $false }
    try {
        $current = [string]$key.GetValue('WeaselRoot')
        if (-not [string]::Equals($current, $ExpectedRoot, [StringComparison]::OrdinalIgnoreCase)) {
            $key.SetValue('WeaselRoot', $ExpectedRoot, [Microsoft.Win32.RegistryValueKind]::String)
        }
        return [string]::Equals(
            [string]$key.GetValue('WeaselRoot'), $ExpectedRoot,
            [StringComparison]::OrdinalIgnoreCase)
    } finally {
        $key.Dispose()
    }
}
function Update-WeaselLanguageProfiles([string]$IconPath) {
    $tipPath = 'SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}\LanguageProfile'
    $profileGuid = '{3D02CAB6-2B8E-4781-BA20-1C9267529467}'
    $updated = @()
    foreach ($view in @('Registry64', 'Registry32')) {
        $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
            [Microsoft.Win32.RegistryHive]::LocalMachine,
            [Microsoft.Win32.RegistryView]::$view)
        try {
            $tipKey = $baseKey.OpenSubKey($tipPath, $true)
            if (-not $tipKey) { continue }
            try {
                foreach ($languageName in $tipKey.GetSubKeyNames()) {
                    $languageKey = $tipKey.OpenSubKey($languageName, $true)
                    if (-not $languageKey) { continue }
                    try {
                        $profileKey = $languageKey.OpenSubKey($profileGuid, $true)
                        if (-not $profileKey) { continue }
                        try {
                            $profileKey.SetValue(
                                'Description', '十年输入法',
                                [Microsoft.Win32.RegistryValueKind]::String)
                            $profileKey.SetValue(
                                'IconFile', $IconPath,
                                [Microsoft.Win32.RegistryValueKind]::String)
                            $profileKey.SetValue(
                                'IconIndex', 0,
                                [Microsoft.Win32.RegistryValueKind]::DWord)
                            if ([string]$profileKey.GetValue('Description') -cne '十年输入法' -or
                                [string]$profileKey.GetValue('IconFile') -ine $IconPath) {
                                throw "Profile branding read-back failed: $view\$languageName"
                            }
                            $updated += "$view\$languageName"
                        } finally {
                            $profileKey.Dispose()
                        }
                    } finally {
                        $languageKey.Dispose()
                    }
                }
            } finally {
                $tipKey.Dispose()
            }
        } finally {
            $baseKey.Dispose()
        }
    }
    if ($updated.Count -eq 0) {
        throw 'Weasel language profiles were not found after installation.'
    }
    return @($updated)
}
function Disable-WeaselServiceNotifications {
    $appIdRoot = 'HKCU:\Software\Classes\AppUserModelId'
    $settingsRoot = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'
    if (-not (Test-Path -LiteralPath $appIdRoot)) { return 0 }
    $disabled = 0
    foreach ($appIdKey in Get-ChildItem -LiteralPath $appIdRoot -ErrorAction SilentlyContinue) {
        $displayName = [string]$appIdKey.GetValue('DisplayName')
        if ($displayName.Trim() -notin @(
                '小狼毫算法服务',
                '小狼毫算法服務',
                'Weasel algorithm service')) {
            continue
        }
        $settingsPath = Join-Path $settingsRoot $appIdKey.PSChildName
        if (-not (Test-Path -LiteralPath $settingsPath)) {
            New-Item -Path $settingsPath -Force | Out-Null
        }
        New-ItemProperty -LiteralPath $settingsPath -Name 'Enabled' `
            -PropertyType DWord -Value 0 -Force | Out-Null
        if ([int](Get-Item -LiteralPath $settingsPath).GetValue('Enabled') -eq 0) {
            $disabled++
        }
    }
    return $disabled
}
function Set-DecadeModeOverlayStartup([string]$ExecutablePath) {
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    New-Item -Path $runKey -Force | Out-Null
    $command = '"' + $ExecutablePath + '" --mode-overlay'
    New-ItemProperty -LiteralPath $runKey -Name 'DecadeIME.ModeOverlay' `
        -PropertyType String -Value $command -Force | Out-Null
    if ([string](Get-Item -LiteralPath $runKey).GetValue('DecadeIME.ModeOverlay') -ne $command) {
        throw 'Could not register the current-user mode overlay startup entry.'
    }
}
function Wait-ProcessExit($Process, [int]$TimeoutMilliseconds, [string]$Name) {
    if (-not $Process.WaitForExit($TimeoutMilliseconds)) {
        throw "$Name did not exit within $([math]::Round($TimeoutMilliseconds / 1000)) seconds."
    }
    if ($Process.ExitCode -ne 0) {
        throw "$Name exited with $($Process.ExitCode)."
    }
}
function Stop-InstalledModeOverlay([string]$ExecutablePath) {
    $matching = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -ieq $ExecutablePath })
    foreach ($item in $matching) {
        Stop-Process -Id $item.ProcessId -Force -ErrorAction SilentlyContinue
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    while ([DateTime]::UtcNow -lt $deadline) {
        $remaining = @(Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
            Where-Object { $_.ExecutablePath -ieq $ExecutablePath })
        if ($remaining.Count -eq 0) { return }
        Start-Sleep -Milliseconds 100
    }
    throw "Could not stop the running application: $ExecutablePath"
}
$weaselInstaller = Join-Path $PackageDirectory 'dependencies\weasel-0.18.0.0-installer.exe'
$rimeIce = Join-Path $PackageDirectory 'dependencies\rime-ice-full.zip'
$app = Join-Path $PackageDirectory '十年输入法.exe'
$configTemplate = Join-Path $PackageDirectory 'config\weasel.custom.yaml'
$profileIconSource = Join-Path $PackageDirectory 'config\ten-years.ico'
$trayIconSource = Join-Path $PackageDirectory 'config\ten-years-tray.ico'
$modeIconSources = @(
    (Join-Path $PackageDirectory 'config\mode-zh.ico'),
    (Join-Path $PackageDirectory 'config\mode-en.ico')
)
$modeBridgeSource = Join-Path $PackageDirectory 'config\decade_mode_bridge.lua'
$englishGlossSource = Join-Path $PackageDirectory 'config\decade_en_gloss.lua'
$englishDataSource = Join-Path $PackageDirectory 'config\decade_en_gloss_data.lua'
$englishCommitSource = Join-Path $PackageDirectory 'config\decade_en_commit.lua'
$englishPhraseSource = Join-Path $PackageDirectory 'config\decade_en_phrases.lua'
$englishPhraseData = Join-Path $PackageDirectory 'config\decade_en_phrases.tsv'
$englishDictionarySource = Join-Path $PackageDirectory 'config\decade_en_gloss.tsv'
$translatorSource = Join-Path $PackageDirectory 'translator'
$translatorRuntimeSource = Join-Path $translatorSource 'runtime'
$translatorModelSource = Join-Path $translatorSource 'model'
$translatorScriptSource = Join-Path $translatorSource 'offline_translator.py'
$brandServerSource = Join-Path $PackageDirectory 'brand-weasel-server.ps1'
$manifestPath = Join-Path $PackageDirectory 'release-manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "Release manifest not found: $manifestPath"
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
foreach ($item in @(
    @{ Path = $weaselInstaller; Hash = $manifest.weaselInstallerSha256; Name = 'Weasel installer' },
    @{ Path = $rimeIce; Hash = $manifest.rimeIceArchiveSha256; Name = 'rime-ice archive' },
    @{ Path = $app; Hash = $manifest.applicationSha256; Name = 'application' },
    @{ Path = $profileIconSource; Hash = $manifest.profileIconSha256; Name = 'profile icon' },
    @{ Path = $trayIconSource; Hash = $manifest.trayIconSha256; Name = 'tray icon' },
    @{ Path = $modeBridgeSource; Hash = $manifest.modeBridgeSha256; Name = 'mode bridge' },
    @{ Path = $englishGlossSource; Hash = $manifest.englishGlossSha256; Name = 'English gloss filter' },
    @{ Path = $englishDataSource; Hash = $manifest.englishDataSourceSha256; Name = 'English glossary cache' },
    @{ Path = $englishCommitSource; Hash = $manifest.englishCommitSha256; Name = 'English commit processor' },
    @{ Path = $englishPhraseSource; Hash = $manifest.englishPhraseSha256; Name = 'English phrase translator' },
    @{ Path = $englishPhraseData; Hash = $manifest.englishPhraseDataSha256; Name = 'English phrase data' },
    @{ Path = $englishDictionarySource; Hash = $manifest.englishDictionarySha256; Name = 'English glossary' })) {
    if (-not (Test-Path -LiteralPath $item.Path -PathType Leaf)) {
        throw "$($item.Name) not found: $($item.Path)"
    }
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $stream = [IO.File]::OpenRead($item.Path)
        try {
            $hash = ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-', '')
        } finally {
            $stream.Dispose()
        }
    } finally {
        $sha.Dispose()
    }
    if ($hash -ne $item.Hash) {
        throw "$($item.Name) failed SHA-256 verification"
    }
}
foreach ($item in @($manifest.translatorFiles)) {
    $translatorPath = Join-Path $translatorSource ($item.path -replace '/', '\')
    if (-not (Test-Path -LiteralPath $translatorPath -PathType Leaf)) {
        throw "Offline translator file not found: $translatorPath"
    }
    if ((Get-Item -LiteralPath $translatorPath).Length -ne [long]$item.bytes -or
        (Get-FileHash -LiteralPath $translatorPath -Algorithm SHA256).Hash -ne $item.sha256) {
        throw "Offline translator file failed verification: $($item.path)"
    }
}
foreach ($item in @($manifest.modeIcons)) {
    $modeIconPath = Join-Path $PackageDirectory ('config\' + $item.name)
    if (-not (Test-Path -LiteralPath $modeIconPath -PathType Leaf)) {
        throw "Mode icon not found: $modeIconPath"
    }
    if ((Get-FileHash -LiteralPath $modeIconPath -Algorithm SHA256).Hash -ne $item.sha256) {
        throw "Mode icon failed SHA-256 verification: $($item.name)"
    }
}
if (-not (Test-Path -LiteralPath $configTemplate -PathType Leaf)) {
    throw "Candidate configuration template not found: $configTemplate"
}
Write-Stage 'stage=preflight-complete'

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
$existing = Get-WeaselRegistry
if ($existing -and -not $Force -and -not $Resume) {
    throw 'An existing Weasel installation was found. Review it first, then pass -Force to run the official upgrade.'
}
$programFiles = [Environment]::GetFolderPath('ProgramFiles')
$weaselRoot = Join-Path $programFiles 'Rime'
$appDirectory = Join-Path $env:LOCALAPPDATA 'DecadeIME'
$desktopEntry = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) '十年输入法.exe'
$rimeUser = Join-Path ([Environment]::GetFolderPath('ApplicationData')) 'Rime'
$profileIconDirectory = Join-Path ([Environment]::GetFolderPath('CommonApplicationData')) 'DecadeIME'
$profileIcon = Join-Path $profileIconDirectory 'ten-years.ico'
$fontDirectory = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts'
$fontRegistry = 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts'
$fontFiles = @(
    @{ File = 'MaShanZheng-Regular.ttf'; Name = 'Ma Shan Zheng (TrueType)' },
    @{ File = 'ZCOOLKuaiLe-Regular.ttf'; Name = 'ZCOOL KuaiLe (TrueType)' },
    @{ File = 'ZCOOLXiaoWei-Regular.ttf'; Name = 'ZCOOL XiaoWei (TrueType)' }
)

$plan = @(
    "Run official Weasel 0.18.0 installer silently. It installs under $weaselRoot\weasel-0.18.0 and registers its TSF text service and language profile.",
    "Add the Weasel registry Run entry and Start Menu shortcuts.",
    "Copy the app to $appDirectory and create $desktopEntry.",
    "Create $rimeUser if needed and add rime-ice files without overwriting existing files.",
    "Select the rime_ice schema when the user has not already customized the schema list.",
    "Write $rimeUser\weasel.custom.yaml with the 十年输入法 candidate appearance.",
    "Install the 十年输入法 icon under $profileIconDirectory and brand Weasel's registered language profiles.",
    "Install the bundled open-license Chinese fonts for the current user.",
    "Point rime-ice schema icons at the 十年输入法 application icon.",
    "Install the passive mode bridge and register the current-user mode overlay startup entry.",
    "Run WeaselDeployer.exe /deploy for the current user."
)
$plan | ForEach-Object { Write-Host "PLAN: $_" }
if (-not $PSCmdlet.ShouldProcess('this Windows workstation', 'Install Weasel and 十年输入法')) {
    Write-Host 'No changes were made.'
    return
}
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Installation requires an elevated PowerShell session.'
}
Write-Stage 'stage=elevated'

if (-not $Resume) {
    $setup = Start-Process -FilePath $weaselInstaller -ArgumentList '/S' -PassThru
    Wait-ProcessExit $setup 180000 'Weasel installer'
    Write-Stage 'stage=weasel-installer-complete'
} else {
    Write-Stage 'stage=weasel-installer-resumed'
}
$registry = Get-WeaselRegistry
if (-not $registry -or -not $registry.InstallDir) { throw 'Weasel registry InstallDir was not created.' }
$weaselInstall = if ($registry.WeaselRoot) {
    $registry.WeaselRoot
} else {
    $versioned = Join-Path $registry.InstallDir 'weasel-0.18.0'
    if (Test-Path -LiteralPath $versioned -PathType Container) { $versioned } else { $registry.InstallDir }
}
$weaselInstall = [IO.Path]::GetFullPath($weaselInstall)
$userWeaselRootRepaired = Repair-WeaselUserRoot $weaselInstall
Write-Host "user-weasel-root-repaired=$userWeaselRootRepaired path=$weaselInstall"
$deployer = Join-Path $weaselInstall 'WeaselDeployer.exe'
$server = Join-Path $weaselInstall 'WeaselServer.exe'
if (-not (Test-Path -LiteralPath $deployer -PathType Leaf)) {
    throw "WeaselDeployer.exe not found under $weaselInstall"
}

Get-Process -Name 'WeaselServer' -ErrorAction SilentlyContinue | ForEach-Object {
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
}
if (Test-Path -LiteralPath $brandServerSource -PathType Leaf) {
    & $brandServerSource -ServerPath $server
} else {
    Write-Warning 'brand-weasel-server.ps1 is missing; the tray tooltip brand was not updated.'
}
Write-Stage 'stage=server-stopped'
New-Item -ItemType Directory -Path $profileIconDirectory -Force | Out-Null
Copy-Item -LiteralPath $profileIconSource -Destination $profileIcon -Force
New-Item -ItemType Directory -Path $fontDirectory -Force | Out-Null
New-Item -Path $fontRegistry -Force | Out-Null
Add-Type -Namespace DecadeIME -Name NativeFont -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("gdi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
public static extern int AddFontResourceEx(string name, uint flags, System.IntPtr reserved);
[System.Runtime.InteropServices.DllImport("gdi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
public static extern bool RemoveFontResourceEx(string name, uint flags, System.IntPtr reserved);
'@ -ErrorAction SilentlyContinue
foreach ($font in $fontFiles) {
    $fontSource = Join-Path $PackageDirectory ('fonts\' + $font.File)
    if (-not (Test-Path -LiteralPath $fontSource -PathType Leaf)) {
        throw "Bundled font not found: $fontSource"
    }
    $fontDestination = Join-Path $fontDirectory $font.File
    $sourceHash = (Get-FileHash -LiteralPath $fontSource -Algorithm SHA256).Hash
    $destinationHash = if (Test-Path -LiteralPath $fontDestination -PathType Leaf) {
        (Get-FileHash -LiteralPath $fontDestination -Algorithm SHA256).Hash
    } else { $null }
    if ($destinationHash -ne $sourceHash) {
        if (Test-Path -LiteralPath $fontDestination -PathType Leaf) {
            [void][DecadeIME.NativeFont]::RemoveFontResourceEx(
                $fontDestination, 0, [IntPtr]::Zero)
        }
        Copy-Item -LiteralPath $fontSource -Destination $fontDestination -Force
    }
    New-ItemProperty -LiteralPath $fontRegistry -Name $font.Name `
        -PropertyType String -Value $fontDestination -Force | Out-Null
    [void][DecadeIME.NativeFont]::AddFontResourceEx($fontDestination, 0, [IntPtr]::Zero)
}
$retiredFonts = @(
    @{ File = 'LongCang-Regular.ttf'; Name = 'Long Cang (TrueType)' }
)
foreach ($retired in $retiredFonts) {
    $retiredPath = Join-Path $fontDirectory $retired.File
    if (Test-Path -LiteralPath $retiredPath -PathType Leaf) {
        [void][DecadeIME.NativeFont]::RemoveFontResourceEx(
            $retiredPath, 0, [IntPtr]::Zero)
    }
    $retiredProperty = Get-ItemProperty -LiteralPath $fontRegistry -Name $retired.Name -ErrorAction SilentlyContinue
    if ($null -ne $retiredProperty) {
        Remove-ItemProperty -LiteralPath $fontRegistry -Name $retired.Name -Force
    }
    if (Test-Path -LiteralPath $retiredPath -PathType Leaf) {
        Remove-Item -LiteralPath $retiredPath -Force
    }
}
Write-Stage 'stage=fonts-installed'
$brandedProfiles = @(Update-WeaselLanguageProfiles $profileIcon)
Write-Host "profile-branded=$($brandedProfiles.Count) icon=$profileIcon"
Write-Stage 'stage=profile-branded'

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($rimeIce)
try {
    $written = 0
    foreach ($entry in $archive.Entries) {
        $relative = $entry.FullName -replace '/', '\'
        if ([string]::IsNullOrWhiteSpace($relative) -or $relative.StartsWith('\')) { continue }
        $destination = [IO.Path]::GetFullPath((Join-Path $rimeUser $relative))
        $rootPath = [IO.Path]::GetFullPath($rimeUser) + [IO.Path]::DirectorySeparatorChar
        if (-not $destination.StartsWith($rootPath, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing archive entry outside Rime user directory: $($entry.FullName)"
        }
        if ($entry.Name -eq '') {
            New-Item -ItemType Directory -Path $destination -Force | Out-Null
            continue
        }
        if (Test-Path -LiteralPath $destination) { continue }
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $destination, $false)
        $written++
    }
    Write-Host "rime-ice files added=$written"
} finally {
    $archive.Dispose()
}
Write-Stage 'stage=rime-ice-extracted'

$defaultCustom = Join-Path $rimeUser 'default.custom.yaml'
$schemaFile = Join-Path $rimeUser 'rime_ice.schema.yaml'
if (-not (Test-Path -LiteralPath $schemaFile -PathType Leaf)) {
    throw "rime_ice.schema.yaml is missing from $rimeUser after extraction."
}
$selectSchema = -not (Test-Path -LiteralPath $defaultCustom -PathType Leaf)
if (-not $selectSchema) {
    $existingDefault = [IO.File]::ReadAllText($defaultCustom)
    $selectSchema = -not ($existingDefault -match '(?m)^\s*schema_list\s*:')
}
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
if ($selectSchema) {
    if ((Test-Path -LiteralPath $defaultCustom -PathType Leaf) -and
        [IO.File]::ReadAllText($defaultCustom).Trim().Length -gt 0 -and
        -not (Test-Path -LiteralPath "$defaultCustom.before-decade-ime.bak")) {
        Copy-Item -LiteralPath $defaultCustom -Destination "$defaultCustom.before-decade-ime.bak"
    }
    $schemaYaml = @'
# Generated by the 十年输入法 installer.
patch:
  schema_list:
    - schema: rime_ice
'@
    [IO.File]::WriteAllText($defaultCustom, $schemaYaml + [Environment]::NewLine, $utf8NoBom)
    Write-Host 'selected schema=rime_ice'
}
Write-Stage 'stage=schema-configured'

$settings = Join-Path $rimeUser 'weasel.custom.yaml'
$writeSettings = $true
if (Test-Path -LiteralPath $settings -PathType Leaf) {
    $currentSettings = [IO.File]::ReadAllText($settings)
    if ($currentSettings.IndexOf('Generated by WinImeNext Settings', [StringComparison]::Ordinal) -ge 0 -or
        $currentSettings.IndexOf('Generated by DecadeIme Settings', [StringComparison]::Ordinal) -ge 0) {
        $writeSettings = $false
        $currentSettings = [regex]::Replace(
            $currentSettings,
            '(?ms)^  show_notifications:[ \t]*(?:true|false)[ \t]*(?:#.*)?\r?\n',
            "  show_notifications:`n    - schema`n",
            1)
        if ($currentSettings -notmatch '(?m)^\s*show_notifications\s*:') {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^patch:\s*$',
                "patch:`n  show_notifications:`n    - schema", 1)
        }
        $currentSettings = [regex]::Replace(
            $currentSettings, '(?m)^\s*preedit_type\s*:.*$',
            '    preedit_type: "composition"', 1)
        if ($currentSettings -notmatch '(?m)^\s*preedit_type\s*:') {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^(\s*inline_preedit\s*:.*)$',
                "`$1`n    preedit_type: `"composition`"", 1)
        }
        $currentSettings = [regex]::Replace(
            $currentSettings, '(?m)^\s*show_notifications_time\s*:.*$',
            '  show_notifications_time: 1200', 1)
        if ($currentSettings -notmatch '(?m)^\s*show_notifications_time\s*:') {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^(\s*show_notifications\s*:.*)$',
                "`$1`n  show_notifications_time: 1200", 1)
        }
        $currentSettings = [regex]::Replace(
            $currentSettings, '(?m)^\s*display_tray_icon\s*:.*$',
            '    display_tray_icon: false', 1)
        if ($currentSettings -notmatch '(?m)^\s*display_tray_icon\s*:') {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^(\s*inline_preedit\s*:.*)$',
                "`$1`n    display_tray_icon: false", 1)
        }
        $currentSettings = $currentSettings.Replace(
            'color_scheme: "winime_next"', 'color_scheme: "DecadeIme"')
        $currentSettings = $currentSettings.Replace(
            '    winime_next:', '    DecadeIme:')
        # Generated colors are #AARRGGBB. Weasel defaults to legacy ABGR, so
        # every generated scheme must declare the format explicitly.
        if ($currentSettings -match '(?m)^([ \t]*)color_format[ \t]*:') {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^([ \t]*)color_format[ \t]*:.*$',
                '${1}color_format: "argb"')
        } else {
            $currentSettings = [regex]::Replace(
                $currentSettings, '(?m)^([ \t]*)name[ \t]*:.*$',
                "`$0`n`$1color_format: `"argb`"", 1)
        }
        # The first candidate's label is independently colored in Weasel.
        # Preserve an existing value; older generated configs fall back to the
        # highlighted candidate text color, matching Weasel's own default.
        if ($currentSettings -notmatch '(?m)^\s*hilited_label_color\s*:') {
            $highlightedText = [regex]::Match(
                $currentSettings,
                '(?m)^[ \t]*hilited_candidate_text_color[ \t]*:[ \t]*(0x[0-9A-Fa-f]{8})')
            $highlightedLabel = if ($highlightedText.Success) {
                $highlightedText.Groups[1].Value
            } else {
                '0xFFFFFFFF'
            }
            $currentSettings = [regex]::Replace(
                $currentSettings,
                '(?m)^([ \t]*)hilited_candidate_text_color[ \t]*:.*$',
                "`$0`n`$1hilited_label_color: $highlightedLabel",
                1)
        }
        # Page size and paging keys belong to rime-ice, not Weasel's style patch.
        $currentSettings = [regex]::Replace(
            $currentSettings,
            '(?ms)^  menu:\r?\n    page_size:[ \t]*\d+[ \t]*(?:#.*)?\r?\n?',
            '')
        [IO.File]::WriteAllText($settings, $currentSettings, $utf8NoBom)
    } elseif (-not (Test-Path -LiteralPath "$settings.before-decade-ime.bak")) {
        Copy-Item -LiteralPath $settings -Destination "$settings.before-decade-ime.bak"
    }
}
if ($writeSettings) {
    $yaml = [IO.File]::ReadAllText($configTemplate)
    [IO.File]::WriteAllText($settings, $yaml, $utf8NoBom)
}
$schemaCustom = Join-Path $rimeUser 'rime_ice.custom.yaml'
$schemaIcon = 'ten-years-tray.ico'
$modeZhIcon = 'mode-zh.ico'
$modeEnIcon = 'mode-en.ico'
$schemaBlock = @"
  # decade-ime:schema-icons:start
  schema:
    icon: "$modeZhIcon"
    ascii_icon: "$modeEnIcon"
    full_icon: "$schemaIcon"
    half_icon: "$schemaIcon"
  # decade-ime:schema-icons:end
"@
$modeBlock = @"
  # decade-ime:mode-bridge:start
  engine/processors/@before 0: lua_processor@*decade_mode_bridge
  engine/processors/@before 1: lua_processor@*decade_en_commit
  # decade-ime:mode-bridge:end
"@
$existingSchema = if (Test-Path -LiteralPath $schemaCustom -PathType Leaf) {
    [IO.File]::ReadAllText($schemaCustom)
} else {
    "# Generated by 十年输入法. Keeps rime-ice settings and brands Weasel icons.`npatch:"
}
$existingSchema = [regex]::Replace($existingSchema,
    '(?ms)^  # decade-ime:schema-icons:start\r?\n.*?^  # decade-ime:schema-icons:end\r?\n?', '')
while ($existingSchema -match '(?ms)^  # decade-ime:mode-bridge:start\r?\n.*?^  # decade-ime:mode-bridge:end\r?\n?') {
    $existingSchema = [regex]::Replace($existingSchema,
        '(?ms)^  # decade-ime:mode-bridge:start\r?\n.*?^  # decade-ime:mode-bridge:end\r?\n?', '')
}
$existingSchema = [regex]::Replace($existingSchema,
    '(?m)^  engine/processors/@before 0: lua_processor@\*decade_mode_bridge\r?\n?', '')
$existingSchema = [regex]::Replace($existingSchema,
    '(?m)^  # decade-ime:mode-bridge:end\r?\n?', '')
$existingSchema = [regex]::Replace($existingSchema,
    '(?m)^  engine/translators/@after last: lua_translator@\*decade_en_phrases\r?\n?', '')
$existingShortcut = 'Control+Up'
$existingSchema = [regex]::Replace($existingSchema,
    '(?ms)^  # decade-ime:preferences:start\r?\n.*?^  # decade-ime:preferences:end\r?\n?', '')
$existingSchema = [regex]::Replace(
    $existingSchema, '(?m)^  menu/page_size:[ \t]*\d+[ \t]*(?:#.*)?\r?\n?', '')
$existingSchema = $existingSchema.TrimEnd() + "`n"
if ($existingSchema -match '(?m)^patch:\s*$') {
    $existingSchema = [regex]::Replace($existingSchema, '(?m)^patch:\s*$',
        ("patch:`n" + $schemaBlock + $modeBlock +
            "  # decade-ime:preferences:start`n" +
            "  menu/page_size: 8`n" +
            "  key_binder/bindings/+:`n" +
            "    - { when: has_menu, accept: Up, send: Page_Up }`n" +
            "    - { when: has_menu, accept: Down, send: Page_Down }`n" +
            "  engine/translators/@after last: lua_translator@*decade_en_phrases`n" +
            "  engine/filters/@after last: lua_filter@*decade_en_gloss`n" +
            "  selector/bindings/Control+Left: previous_candidate`n" +
            "  selector/bindings/Control+Right: next_candidate`n" +
            "  editor/bindings/${existingShortcut}: commit_comment`n" +
            "  decade_en_gloss/enabled: true`n" +
            "  decade_en_gloss/commit_shortcut: `"$existingShortcut`"`n" +
            "  # decade-ime:preferences:end`n"), 1)
} else {
    $existingSchema = $existingSchema.TrimEnd() + "`npatch:`n" + $schemaBlock + $modeBlock +
        "  # decade-ime:preferences:start`n" +
        "  menu/page_size: 8`n" +
        "  key_binder/bindings/+:`n" +
        "    - { when: has_menu, accept: Up, send: Page_Up }`n" +
        "    - { when: has_menu, accept: Down, send: Page_Down }`n" +
        "  engine/translators/@after last: lua_translator@*decade_en_phrases`n" +
        "  engine/filters/@after last: lua_filter@*decade_en_gloss`n" +
        "  selector/bindings/Control+Left: previous_candidate`n" +
        "  selector/bindings/Control+Right: next_candidate`n" +
        "  editor/bindings/${existingShortcut}: commit_comment`n" +
        "  decade_en_gloss/enabled: true`n" +
        "  decade_en_gloss/commit_shortcut: `"$existingShortcut`"`n" +
        "  # decade-ime:preferences:end`n"
}
[IO.File]::WriteAllText($schemaCustom, $existingSchema, $utf8NoBom)
Copy-Item -LiteralPath $profileIconSource -Destination (Join-Path $rimeUser 'ten-years.ico') -Force
Copy-Item -LiteralPath $trayIconSource -Destination (Join-Path $rimeUser $schemaIcon) -Force
foreach ($modeIconSource in $modeIconSources) {
    Copy-Item -LiteralPath $modeIconSource -Destination (Join-Path $rimeUser (Split-Path -Leaf $modeIconSource)) -Force
}
$luaDirectory = Join-Path $rimeUser 'lua'
New-Item -ItemType Directory -Path $luaDirectory -Force | Out-Null
Copy-Item -LiteralPath $modeBridgeSource `
    -Destination (Join-Path $luaDirectory 'decade_mode_bridge.lua') -Force
Copy-Item -LiteralPath $englishGlossSource `
    -Destination (Join-Path $luaDirectory 'decade_en_gloss.lua') -Force
Copy-Item -LiteralPath $englishDataSource `
    -Destination (Join-Path $luaDirectory 'decade_en_gloss_data.lua') -Force
Copy-Item -LiteralPath $englishCommitSource `
    -Destination (Join-Path $luaDirectory 'decade_en_commit.lua') -Force
Copy-Item -LiteralPath $englishPhraseSource `
    -Destination (Join-Path $luaDirectory 'decade_en_phrases.lua') -Force
Copy-Item -LiteralPath $englishPhraseData `
    -Destination (Join-Path $luaDirectory 'decade_en_phrases.tsv') -Force
Copy-Item -LiteralPath $englishDictionarySource `
    -Destination (Join-Path $luaDirectory 'decade_en_gloss.tsv') -Force
Write-Stage 'stage=appearance-configured'

$deploy = Start-Process -FilePath $deployer -ArgumentList '/deploy' -PassThru
Wait-ProcessExit $deploy 900000 'WeaselDeployer /deploy'
Write-Stage 'stage=deploy-complete'
if (Test-Path -LiteralPath $server -PathType Leaf) {
    $runKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run'
    New-Item -Path $runKey -Force | Out-Null
    New-ItemProperty -LiteralPath $runKey -Name 'WeaselServer' `
        -PropertyType String -Value ('"' + $server + '"') -Force | Out-Null
    Start-Process -FilePath $server | Out-Null
}
Write-Stage 'stage=server-started'
$suppressedNotifications = 0
for ($attempt = 0; $attempt -lt 12 -and $suppressedNotifications -eq 0; $attempt++) {
    $suppressedNotifications = Disable-WeaselServiceNotifications
    if ($suppressedNotifications -eq 0) { Start-Sleep -Milliseconds 500 }
}
Write-Host "weasel-service-notifications=$suppressedNotifications"
Write-Stage 'stage=service-notifications-suppressed'

$installedExe = Join-Path $appDirectory '十年输入法.exe'
Stop-InstalledModeOverlay $installedExe
Stop-InstalledModeOverlay $desktopEntry
$installedTranslator = Join-Path $appDirectory 'translator'
if (Test-Path -LiteralPath $installedTranslator -PathType Container) {
    Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
        Where-Object {
            $_.ExecutablePath -like "$installedTranslator\*" -or
            ($_.CommandLine -and $_.CommandLine -like "*$installedTranslator*")
        } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 300
}
New-Item -ItemType Directory -Path $appDirectory -Force | Out-Null
Copy-Item -LiteralPath $app -Destination (Join-Path $appDirectory '十年输入法.exe') -Force
Copy-Item -LiteralPath $app -Destination $desktopEntry -Force
if (Test-Path -LiteralPath $installedTranslator -PathType Container) {
    $resolvedInstalledTranslator = [IO.Path]::GetFullPath($installedTranslator)
    $expectedTranslatorPrefix = [IO.Path]::GetFullPath($appDirectory) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolvedInstalledTranslator.StartsWith($expectedTranslatorPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to replace translator outside the application directory: $resolvedInstalledTranslator"
    }
    Remove-Item -LiteralPath $resolvedInstalledTranslator -Recurse -Force
}
Copy-Item -LiteralPath $translatorSource -Destination $installedTranslator -Recurse -Force
Set-DecadeModeOverlayStartup (Join-Path $appDirectory '十年输入法.exe')
Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
    Where-Object {
        $_.ExecutablePath -like "$appDirectory\*" -and
        $_.CommandLine -match '--mode-overlay'
    } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Process -FilePath (Join-Path $appDirectory '十年输入法.exe') `
    -ArgumentList '--mode-overlay' | Out-Null
$translatorPython = Join-Path $installedTranslator 'runtime\pythonw.exe'
$installedPyc = @(Get-ChildItem -LiteralPath $installedTranslator -Recurse -File -Filter '*.pyc' -ErrorAction SilentlyContinue)
if ($installedPyc.Count -gt 0) {
    $installedPyc | Remove-Item -Force
}
$installedPycache = @(Get-ChildItem -LiteralPath $installedTranslator -Recurse -Directory -Filter '__pycache__' -ErrorAction SilentlyContinue)
foreach ($cacheDirectory in $installedPycache) {
    if (@(Get-ChildItem -LiteralPath $cacheDirectory.FullName -Force -ErrorAction SilentlyContinue).Count -eq 0) {
        Remove-Item -LiteralPath $cacheDirectory.FullName -Force
    }
}
$probeState = Join-Path $rimeUser ('translator-smoke-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $probeState -Force | Out-Null
try {
    [IO.File]::WriteAllText(
        (Join-Path $probeState 'decade-en-queue.tsv'),
        "dengyideng`t等一等`n",
        [Text.UTF8Encoding]::new($false))
    $probe = Start-Process -FilePath $translatorPython -ArgumentList @(
        '-B', '-S', (Join-Path $installedTranslator 'offline_translator.py'),
        '--runtime-dir', (Join-Path $installedTranslator 'runtime'),
        '--model-dir', (Join-Path $installedTranslator 'model'),
        '--state-dir', $probeState, '--once') -PassThru -WindowStyle Hidden
    if (-not $probe.WaitForExit(120000)) {
        Stop-Process -Id $probe.Id -Force -ErrorAction SilentlyContinue
        throw 'Offline translator smoke test timed out.'
    }
    if ($probe.ExitCode -ne 0) {
        throw "Offline translator smoke test exited with $($probe.ExitCode)."
    }
    $probeCache = Join-Path $probeState 'decade-en-cache.tsv'
    if (-not (Test-Path -LiteralPath $probeCache -PathType Leaf) -or
        -not ((Get-Content -LiteralPath $probeCache -Raw -Encoding UTF8) -match '(?m)^dengyideng\twait a minute\s*$')) {
        throw 'Offline translator smoke test did not produce the expected cached translation.'
    }
} finally {
    if (Test-Path -LiteralPath $probeState) {
        Remove-Item -LiteralPath $probeState -Recurse -Force -ErrorAction SilentlyContinue
    }
}
Write-Host "installed=$($appDirectory)\十年输入法.exe"
Write-Host "desktop=$desktopEntry"
Write-Host 'Installation complete. Sign out and back in if the input method does not appear immediately.'
Write-Stage 'stage=complete'
