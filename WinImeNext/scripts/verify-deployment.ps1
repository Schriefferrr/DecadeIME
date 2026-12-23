param(
    [string]$PackageDirectory = '',
    [switch]$IncludeRuntimeState
)

$ErrorActionPreference = 'Stop'
if (-not $PackageDirectory) { $PackageDirectory = Split-Path -Parent $PSScriptRoot }
$weasel = Join-Path $PackageDirectory 'dependencies\weasel-0.18.0.0-installer.exe'
$rimeIce = Join-Path $PackageDirectory 'dependencies\rime-ice-full.zip'
$rimeWubi = Join-Path $PackageDirectory 'dependencies\rime-wubi.zip'
$rimePinyinSimp = Join-Path $PackageDirectory 'dependencies\rime-pinyin-simp.zip'
$app = Join-Path $PackageDirectory '十年输入法.exe'
$maintenanceLauncher = Join-Path $PackageDirectory '安装十年输入法.exe'
$uninstallLauncher = Join-Path $PackageDirectory '卸载十年输入法.exe'
$profileIconPackage = Join-Path $PackageDirectory 'config\ten-years.ico'
$trayIconPackage = Join-Path $PackageDirectory 'config\ten-years-tray.ico'
$modeIconPackages = @(
    (Join-Path $PackageDirectory 'config\mode-zh.ico'),
    (Join-Path $PackageDirectory 'config\mode-en.ico')
)
$modeBridgePackage = Join-Path $PackageDirectory 'config\decade_mode_bridge.lua'
$englishGlossPackage = Join-Path $PackageDirectory 'config\decade_en_gloss.lua'
$englishDataPackage = Join-Path $PackageDirectory 'config\decade_en_gloss_data.lua'
$englishCommitPackage = Join-Path $PackageDirectory 'config\decade_en_commit.lua'
$englishPhrasePackage = Join-Path $PackageDirectory 'config\decade_en_phrases.lua'
$englishPhraseDataPackage = Join-Path $PackageDirectory 'config\decade_en_phrases.tsv'
$englishDictionaryPackage = Join-Path $PackageDirectory 'config\decade_en_gloss.tsv'
$translatorPackage = Join-Path $PackageDirectory 'translator'
$translatorRuntimePackage = Join-Path $translatorPackage 'runtime'
$translatorModelPackage = Join-Path $translatorPackage 'model'
$translatorScriptPackage = Join-Path $translatorPackage 'offline_translator.py'
$manifestPath = Join-Path $PackageDirectory 'release-manifest.json'
$issues = New-Object System.Collections.Generic.List[string]

function Check-File([string]$Path, [string]$ExpectedHash, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        $issues.Add("missing $Name`: $Path")
        return
    }
    $hash = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    if ($ExpectedHash -and $hash -ne $ExpectedHash) {
        $issues.Add("hash mismatch $Name`: expected=$ExpectedHash actual=$hash")
    }
    Write-Host "ok $Name sha256=$hash bytes=$((Get-Item -LiteralPath $Path).Length)"
}

if (Test-Path -LiteralPath $manifestPath) {
    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    Check-File $app $manifest.applicationSha256 'application'
    Check-File $weasel $manifest.weaselInstallerSha256 'Weasel installer'
    Check-File $rimeIce $manifest.rimeIceArchiveSha256 'rime-ice archive'
    Check-File $rimeWubi $manifest.rimeWubiArchiveSha256 'rime-wubi archive'
    Check-File $rimePinyinSimp $manifest.rimePinyinSimpArchiveSha256 'rime-pinyin-simp archive'
    Check-File $maintenanceLauncher $manifest.maintenanceLauncherSha256 'maintenance launcher'
    Check-File $uninstallLauncher $manifest.uninstallLauncherSha256 'uninstall launcher'
    Check-File $profileIconPackage $manifest.profileIconSha256 'profile icon'
    Check-File $trayIconPackage $manifest.trayIconSha256 'tray icon'
    foreach ($modeIconPackage in $modeIconPackages) {
        $name = Split-Path -Leaf $modeIconPackage
        $entry = @($manifest.modeIcons) | Where-Object { $_.name -eq $name } | Select-Object -First 1
        if (-not $entry) {
            $issues.Add("missing manifest entry for $name")
        } else {
            Check-File $modeIconPackage $entry.sha256 $name
        }
    }
    Check-File $modeBridgePackage $manifest.modeBridgeSha256 'mode bridge'
    Check-File $englishGlossPackage $manifest.englishGlossSha256 'English gloss filter'
    Check-File $englishDataPackage $manifest.englishDataSourceSha256 'English glossary cache'
    Check-File $englishPhrasePackage $manifest.englishPhraseSha256 'English phrase translator'
    Check-File $englishPhraseDataPackage $manifest.englishPhraseDataSha256 'English phrase data'
    Check-File $englishCommitPackage $manifest.englishCommitSha256 'English commit processor'
    Check-File $englishDictionaryPackage $manifest.englishDictionarySha256 'English glossary'
    foreach ($item in @($manifest.translatorFiles)) {
        $path = Join-Path $translatorPackage ($item.path -replace '/', '\')
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            $issues.Add("missing offline translator file: $path")
        } elseif ((Get-Item -LiteralPath $path).Length -ne [long]$item.bytes -or
            (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $item.sha256) {
            $issues.Add("offline translator file mismatch: $($item.path)")
        }
    }
    foreach ($obsolete in @(
                 '十年输入法安装入口.exe',
                 'install.ps1',
                 'uninstall.ps1',
                 'launch-install.ps1',
                 'brand-weasel-server.ps1')) {
        if (Test-Path -LiteralPath (Join-Path $PackageDirectory $obsolete)) {
            $issues.Add("obsolete maintenance entry is still packaged: $obsolete")
        }
    }
    Write-Host "manifest version=$($manifest.version) runtime=$($manifest.runtime)"
} else {
    $issues.Add("missing manifest: $manifestPath")
}

$programFiles = [Environment]::GetFolderPath('ProgramFiles')
$weaselRegistry = $null
foreach ($view in @('Registry64', 'Registry32')) {
    try {
        $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
            [Microsoft.Win32.RegistryHive]::LocalMachine,
            [Microsoft.Win32.RegistryView]::$view)
        try {
            $key = $baseKey.OpenSubKey('SOFTWARE\Rime\Weasel')
            if ($key) {
                try {
                    $weaselRegistry = [pscustomobject]@{
                        InstallDir = [string]$key.GetValue('InstallDir')
                        WeaselRoot = [string]$key.GetValue('WeaselRoot')
                    }
                } finally { $key.Dispose() }
            }
        } finally { $baseKey.Dispose() }
    } catch {}
    if ($weaselRegistry) { break }
}
$installDir = if ($weaselRegistry) { $weaselRegistry.InstallDir } else { $null }
$weaselRoot = if ($weaselRegistry) { $weaselRegistry.WeaselRoot } else { $null }
$deployerCandidates = @()
if ($installDir) {
    $deployerCandidates += Join-Path $installDir 'WeaselDeployer.exe'
    $deployerCandidates += Get-ChildItem -LiteralPath $installDir -Directory -Filter 'weasel-*' `
        -ErrorAction SilentlyContinue |
        ForEach-Object { Join-Path $_.FullName 'WeaselDeployer.exe' }
}
if ($weaselRoot) {
    $deployerCandidates += Join-Path $weaselRoot 'WeaselDeployer.exe'
}
$deployer = $deployerCandidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
    Select-Object -First 1

function Get-WeaselProfiles {
    $profiles = @()
    $tipPath = 'SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}\LanguageProfile'
    $profileGuid = '{3D02CAB6-2B8E-4781-BA20-1C9267529467}'
    $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
        [Microsoft.Win32.RegistryHive]::LocalMachine,
        [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $tipKey = $baseKey.OpenSubKey($tipPath)
        if ($tipKey) {
            try {
                foreach ($languageName in $tipKey.GetSubKeyNames()) {
                    $languageKey = $tipKey.OpenSubKey($languageName)
                    if (-not $languageKey) { continue }
                    try {
                        $profileKey = $languageKey.OpenSubKey($profileGuid)
                        if ($profileKey) {
                            try {
                                $profiles += [pscustomobject]@{
                                    Language = $languageName
                                    Description = [string]$profileKey.GetValue('Description')
                                    IconFile = [string]$profileKey.GetValue('IconFile')
                                    IconIndex = $profileKey.GetValue('IconIndex')
                                    Enabled = ([int]$profileKey.GetValue('Enable') -eq 1)
                                }
                            } finally {
                                $profileKey.Dispose()
                            }
                        }
                    } finally {
                        $languageKey.Dispose()
                    }
                }
            } finally {
                $tipKey.Dispose()
            }
        }
    } finally {
        $baseKey.Dispose()
    }
    return @($profiles)
}

$tip = 'HKLM:\SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}'
$weaselProfiles = @(Get-WeaselProfiles)
$weaselProfile = $weaselProfiles |
    Where-Object { $_.Language -ieq '0x00000804' -and $_.Enabled } |
    Select-Object -First 1
if (-not $weaselProfile) {
    $weaselProfile = $weaselProfiles | Where-Object { $_.Enabled } |
        Select-Object -First 1
}
if (-not $weaselProfile) {
    $weaselProfile = $weaselProfiles | Select-Object -First 1
}
$appData = [Environment]::GetFolderPath('ApplicationData')
$programData = [Environment]::GetFolderPath('CommonApplicationData')
$rimeUser = Join-Path $appData 'Rime'
$custom = Join-Path $rimeUser 'weasel.custom.yaml'
$defaultCustom = Join-Path $rimeUser 'default.custom.yaml'
$installedApp = Join-Path $env:LOCALAPPDATA 'DecadeIME\十年输入法.exe'
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) '十年输入法.exe'
$profileIcon = Join-Path $programData 'DecadeIME\ten-years.ico'
$profileTip = '0804:{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}{3D02CAB6-2B8E-4781-BA20-1C9267529467}'
$userInputTips = @()
try {
    foreach ($language in Get-WinUserLanguageList) {
        $userInputTips += @($language.InputMethodTips)
    }
} catch {}

$state = [ordered]@{
    weaselRegistry = [bool]$weaselRegistry
    weaselInstallDir = $installDir
    weaselDeployer = if ($deployer) { $deployer } else { $null }
    weaselTipRegistered = Test-Path -LiteralPath $tip
    weaselProfileRegistered = [bool]$weaselProfile
    weaselProfileLanguage = if ($weaselProfile) { $weaselProfile.Language } else { $null }
    weaselProfileEnabled = if ($weaselProfile) { $weaselProfile.Enabled } else { $false }
    weaselProfileDescription = if ($weaselProfile) { $weaselProfile.Description } else { $null }
    weaselProfileIconFile = if ($weaselProfile) { $weaselProfile.IconFile } else { $null }
    weaselProfileIconExists = Test-Path -LiteralPath $profileIcon -PathType Leaf
    weaselProfileBranded = [bool](
        $weaselProfile -and
        $weaselProfile.Description -ceq '十年输入法' -and
        $weaselProfile.IconFile -ieq $profileIcon -and
        (Test-Path -LiteralPath $profileIcon -PathType Leaf))
    weaselProfileInUserLanguageList = $userInputTips -icontains $profileTip
    rimeUserDirectory = $rimeUser
    rimeUserDirectoryExists = Test-Path -LiteralPath $rimeUser -PathType Container
    weaselCustomExists = Test-Path -LiteralPath $custom -PathType Leaf
    rimeIceSchemaExists = Test-Path -LiteralPath (Join-Path $rimeUser 'rime_ice.schema.yaml') -PathType Leaf
    wubiSchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'wubi86.schema.yaml') -PathType Leaf
    wubiPinyinSchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'wubi_pinyin.schema.yaml') -PathType Leaf
    wubiTradSchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'wubi_trad.schema.yaml') -PathType Leaf
    pinyinSimpSchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'pinyin_simp.schema.yaml') -PathType Leaf
    shuangpinFlypySchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'double_pinyin_flypy.schema.yaml') -PathType Leaf
    shuangpinAbcSchemaInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'double_pinyin_abc.schema.yaml') -PathType Leaf
    rimeIceSchemaSelected = if (Test-Path -LiteralPath $defaultCustom -PathType Leaf) {
        [IO.File]::ReadAllText($defaultCustom) -match '(?m)^\s*-\s*schema\s*:\s*rime_ice\s*$'
    } else { $false }
    wubiSchemasEnabled = if (Test-Path -LiteralPath $defaultCustom -PathType Leaf) {
        $defaultText = [IO.File]::ReadAllText($defaultCustom)
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*wubi86\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*wubi_pinyin\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*wubi_trad\s*$'
    } else { $false }
    shuangpinSchemasEnabled = if (Test-Path -LiteralPath $defaultCustom -PathType Leaf) {
        $defaultText = [IO.File]::ReadAllText($defaultCustom)
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_abc\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_mspy\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_sogou\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_flypy\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_ziguang\s*$' -and
        $defaultText -match '(?m)^\s*-\s*schema\s*:\s*double_pinyin_jiajia\s*$'
    } else { $false }
    installedApplication = if (Test-Path -LiteralPath $installedApp -PathType Leaf) { $installedApp } else { $null }
    desktopEntry = if (Test-Path -LiteralPath $desktopShortcut -PathType Leaf) { $desktopShortcut } else { $null }
    modeBridgeInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_mode_bridge.lua') -PathType Leaf
    englishGlossInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_gloss.lua') -PathType Leaf
    englishDataInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_gloss_data.lua') -PathType Leaf
    englishCommitInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_commit.lua') -PathType Leaf
    englishPhraseInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_phrases.lua') -PathType Leaf
    englishPhraseDataInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_phrases.tsv') -PathType Leaf
    englishDictionaryInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'lua\decade_en_gloss.tsv') -PathType Leaf
    translatorRuntimeInstalled = Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'DecadeIME\translator\runtime\pythonw.exe') -PathType Leaf
    translatorModelInstalled = Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'DecadeIME\translator\model\model.bin') -PathType Leaf
    translatorScriptInstalled = Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'DecadeIME\translator\offline_translator.py') -PathType Leaf
    trayIconInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'ten-years-tray.ico') -PathType Leaf
    modeZhIconInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'mode-zh.ico') -PathType Leaf
    modeEnIconInstalled = Test-Path -LiteralPath (Join-Path $rimeUser 'mode-en.ico') -PathType Leaf
}
if (Test-Path -LiteralPath $custom -PathType Leaf) {
    $customText = [IO.File]::ReadAllText($custom)
    $state['weaselColorSchemeDecadeIme'] = $customText -match '(?m)^\s*color_scheme\s*:\s*"?DecadeIme"?\s*$'
    $state['weaselTrayIconHidden'] = $customText -match '(?m)^\s*display_tray_icon\s*:\s*false\s*$'
}
$schemaCustomPath = Join-Path $rimeUser 'rime_ice.custom.yaml'
if (Test-Path -LiteralPath $schemaCustomPath -PathType Leaf) {
    $schemaCustomText = [IO.File]::ReadAllText($schemaCustomPath)
    $state['rimePageSizeConfigured'] = $schemaCustomText -match '(?m)^\s*menu/page_size\s*:\s*\d+\s*$'
    $state['rimeArrowPagingConfigured'] =
        $schemaCustomText -match 'accept:\s*Up,\s*send:\s*Page_Up' -and
        $schemaCustomText -match 'accept:\s*Down,\s*send:\s*Page_Down'
    $state['rimeModeBridgeCount'] = ([regex]::Matches(
        $schemaCustomText, 'decade-ime:mode-bridge:start')).Count
    $state['rimeEnglishGlossConfigured'] =
        $schemaCustomText -match 'engine/filters/@after last:\s*lua_filter@\*decade_en_gloss'
    $state['rimeEnglishShortcutConfigured'] =
        $schemaCustomText -match 'editor/bindings/Control\+Up:\s*commit_comment'
    $state['rimeCandidateHighlightConfigured'] =
        $schemaCustomText -match 'selector/bindings/Control\+Left:\s*previous_candidate' -and
        $schemaCustomText -match 'selector/bindings/Control\+Right:\s*next_candidate'
    $state['rimeCaretKeysRemainPlain'] =
        $schemaCustomText -notmatch 'accept:\s*(?:Alt|Control)\+(?:Left|Right)'
    $state['rimeEnglishCommitProcessorConfigured'] =
        $schemaCustomText -match 'engine/processors/@before 1:\s*lua_processor@\*decade_en_commit'
    $state['rimeEnglishCommitShortcutConfigured'] =
        $schemaCustomText -match 'decade_en_gloss/commit_shortcut:\s*"?Control\+Up"?'
    $state['rimeEnglishPhraseTranslatorConfigured'] =
        $schemaCustomText -match 'engine/translators/@after last:\s*lua_translator@\*decade_en_phrases'
}
if ($IncludeRuntimeState) {
    $state['weaselServerRunning'] = @(Get-Process -Name 'WeaselServer' -ErrorAction SilentlyContinue).Count -gt 0
    $serverPath = Join-Path $installDir 'WeaselServer.exe'
    if ($installDir) {
        $serverCandidates = @(
            $serverPath,
            (Get-ChildItem -LiteralPath $installDir -Directory -Filter 'weasel-*' -ErrorAction SilentlyContinue |
                ForEach-Object { Join-Path $_.FullName 'WeaselServer.exe' })
        ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf }
        $installedServer = $serverCandidates | Select-Object -First 1
        if ($installedServer) {
            $serverHash = (Get-FileHash -LiteralPath $installedServer -Algorithm SHA256).Hash
            $state['weaselServerUnofficialPatched'] =
                $serverHash -eq '54DC3C61E25F801CFCAFC82AE511FAEC3B62B2C7841962F1AA43BE76840E98A9'
            $state['weaselServerSha256'] = $serverHash
        }
    }
    $state['weaselServerStartupRegistered'] = [bool](
        (Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).
            'WeaselServer')
    $builtSchema = Join-Path $rimeUser 'build\rime_ice.schema.yaml'
    if (Test-Path -LiteralPath $builtSchema -PathType Leaf) {
        $builtText = [IO.File]::ReadAllText($builtSchema)
        $pageMatch = [regex]::Match($builtText, '(?m)^\s*page_size:\s*(\d+)\s*$')
        $state['builtRimePageSize'] = if ($pageMatch.Success) { [int]$pageMatch.Groups[1].Value } else { $null }
        $state['builtRimeArrowPaging'] =
            $builtText -match 'accept:\s*Up,\s*send:\s*Page_Up' -and
            $builtText -match 'accept:\s*Down,\s*send:\s*Page_Down'
    }
    $state['modeOverlayRunning'] = @(
        Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
            Where-Object {
                $_.ExecutablePath -ieq $installedApp -and
                $_.CommandLine -match '--mode-overlay'
            }).Count -gt 0
    $state['modeOverlayStartupRegistered'] = [bool](
        (Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).
            'DecadeIME.ModeOverlay')
    $translatorStatus = Join-Path $rimeUser 'decade-en-worker.txt'
    $state['translatorWorkerReady'] = if (Test-Path -LiteralPath $translatorStatus -PathType Leaf) {
        ([IO.File]::ReadAllText($translatorStatus)).StartsWith("ready`t")
    } else { $false }
    $state['translatorWorkerRunning'] = @(
        Get-CimInstance Win32_Process -ErrorAction SilentlyContinue |
            Where-Object { $_.CommandLine -and $_.CommandLine -like '*offline_translator.py*' }).Count -gt 0
}

if ($issues.Count -gt 0) {
    Write-Host 'PACKAGE: FAILED'
    $issues | ForEach-Object { Write-Host "issue=$_" }
    exit 1
}
Write-Host 'PACKAGE: OK'
if ($IncludeRuntimeState) {
    $state | ConvertTo-Json | Write-Host
} else {
    Write-Host 'Use -IncludeRuntimeState to inspect this machine (read-only).'
}
