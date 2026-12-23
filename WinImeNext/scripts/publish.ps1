param(
    [ValidateSet('Release')]
    [string]$Configuration = 'Release',
    [string]$Version = '57',
    [string]$DownloadsDirectory = '',
    [string]$OutputDirectory = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $root
$artifacts = Join-Path $repo 'artifacts'
if (-not $DownloadsDirectory) { $DownloadsDirectory = Join-Path $artifacts 'downloads' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $artifacts "publish\DecadeIME-v$Version" }
$dotnet = Join-Path $artifacts 'tooling\dotnet\dotnet.exe'
$weasel = Join-Path $DownloadsDirectory 'weasel-0.18.0.0-installer.exe'
$rimeIce = Join-Path $DownloadsDirectory 'rime-ice-full.zip'
$rimeWubi = Join-Path $DownloadsDirectory 'rime-wubi.zip'
$rimePinyinSimp = Join-Path $DownloadsDirectory 'rime-pinyin-simp.zip'
$expectedWeasel = 'F2EEBDC008DF4516A3392FB581885974A1AF4A66AEF8609BBDC9F7910B9943A8'
$expectedRimeIce = '736D7EBF56D38C49C4A0A6B030AACF0358A4193178FB87896C3A18B884EB6484'
$expectedRimeWubi = '8DF0F5D975AE3777C87F0FE75847EE465F39553B3C2DF67996C008D44FF385F8'
$expectedRimePinyinSimp = '2B44FF55B51F9514C3D72EA09112B8101AC40D7D08E9B921B1ABFE08C7EDFDB6'

function Assert-Hash([string]$Path, [string]$Expected, [string]$Name) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Name is missing: $Path"
    }
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    if ($actual -ne $Expected) {
        throw "$Name SHA-256 mismatch. expected=$Expected actual=$actual"
    }
}

if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "Portable .NET SDK not found: $dotnet"
}
Assert-Hash $weasel $expectedWeasel 'Weasel installer'
Assert-Hash $rimeIce $expectedRimeIce 'rime-ice archive'
Assert-Hash $rimeWubi $expectedRimeWubi 'rime-wubi archive'
Assert-Hash $rimePinyinSimp $expectedRimePinyinSimp 'rime-pinyin-simp archive'

if (Test-Path -LiteralPath $OutputDirectory) {
    $resolved = [IO.Path]::GetFullPath($OutputDirectory)
    $publishRoot = [IO.Path]::GetFullPath((Join-Path $artifacts 'publish')) + [IO.Path]::DirectorySeparatorChar
    if (-not $resolved.StartsWith($publishRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to replace an output outside artifacts\publish: $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
New-Item -ItemType Directory -Path $OutputDirectory | Out-Null

& $dotnet test (Join-Path $root 'tests\WinImeNext.Core.Tests\WinImeNext.Core.Tests.csproj') `
    --nologo --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $dotnet test (Join-Path $root 'tests\WinImeNext.Settings.Core.Tests\WinImeNext.Settings.Core.Tests.csproj') `
    --nologo --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $dotnet test (Join-Path $root 'tests\WinImeNext.Settings.Tests\WinImeNext.Settings.Tests.csproj') `
    --nologo --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$appDirectory = Join-Path $OutputDirectory 'app'
& $dotnet publish (Join-Path $root 'src\WinImeNext.Settings\WinImeNext.Settings.csproj') `
    -c $Configuration -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false `
    -o $appDirectory --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$publishedExe = Join-Path $appDirectory 'WinImeNext.Settings.exe'
if (-not (Test-Path -LiteralPath $publishedExe -PathType Leaf)) {
    throw "Published executable was not produced: $publishedExe"
}
Copy-Item -LiteralPath $publishedExe -Destination (Join-Path $OutputDirectory '十年输入法.exe')
Remove-Item -LiteralPath $appDirectory -Recurse -Force

$launcherExe = Join-Path $OutputDirectory '_DecadeIMELauncher.exe'
& (Join-Path $root 'src\WinImeNext.Launcher\build-launcher.ps1') -OutputPath $launcherExe
if (-not (Test-Path -LiteralPath $launcherExe -PathType Leaf)) {
    throw "Published maintenance launcher was not produced: $launcherExe"
}
Copy-Item -LiteralPath $launcherExe -Destination (Join-Path $OutputDirectory '安装十年输入法.exe')
Copy-Item -LiteralPath $launcherExe -Destination (Join-Path $OutputDirectory '卸载十年输入法.exe')
Remove-Item -LiteralPath $launcherExe -Force

$configSource = Join-Path $OutputDirectory '_configgen'
& $dotnet run --project (Join-Path $root 'src\WinImeNext.Settings.Cli\WinImeNext.Settings.Cli.csproj') `
    -- write $configSource
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$configDirectory = Join-Path $OutputDirectory 'config'
New-Item -ItemType Directory -Path $configDirectory | Out-Null
Copy-Item -LiteralPath (Join-Path $configSource 'weasel.custom.yaml') `
    -Destination (Join-Path $configDirectory 'weasel.custom.yaml')
$profileIconSource = Join-Path $root 'src\WinImeNext.Settings\Assets\ten-years.ico'
Copy-Item -LiteralPath $profileIconSource `
    -Destination (Join-Path $configDirectory 'ten-years.ico')
$trayIconSource = Join-Path $root 'src\WinImeNext.Settings\Assets\ten-years-tray.ico'
Copy-Item -LiteralPath $trayIconSource `
    -Destination (Join-Path $configDirectory 'ten-years-tray.ico')
$modeIconSources = @(
    (Join-Path $root 'src\WinImeNext.Settings\Assets\mode-zh.ico'),
    (Join-Path $root 'src\WinImeNext.Settings\Assets\mode-en.ico')
)
foreach ($modeIconSource in $modeIconSources) {
    Copy-Item -LiteralPath $modeIconSource -Destination (Join-Path $configDirectory (Split-Path -Leaf $modeIconSource))
}
$modeBridgeSource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_mode_bridge.lua'
if (-not (Test-Path -LiteralPath $modeBridgeSource -PathType Leaf)) {
    throw "Canonical mode bridge source not found: $modeBridgeSource"
}
Copy-Item -LiteralPath $modeBridgeSource `
    -Destination (Join-Path $configDirectory 'decade_mode_bridge.lua')
$englishGlossSource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_gloss.lua'
$englishDataSource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_gloss_data.lua'
$englishCommitSource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_commit.lua'
$englishPhraseSource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_phrases.lua'
$englishPhraseData = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_phrases.tsv'
$englishDictionarySource = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_gloss.tsv'
Copy-Item -LiteralPath $englishGlossSource -Destination (Join-Path $configDirectory 'decade_en_gloss.lua')
Copy-Item -LiteralPath $englishDataSource -Destination (Join-Path $configDirectory 'decade_en_gloss_data.lua')
Copy-Item -LiteralPath $englishCommitSource -Destination (Join-Path $configDirectory 'decade_en_commit.lua')
Copy-Item -LiteralPath $englishPhraseSource -Destination (Join-Path $configDirectory 'decade_en_phrases.lua')
Copy-Item -LiteralPath $englishPhraseData -Destination (Join-Path $configDirectory 'decade_en_phrases.tsv')
Copy-Item -LiteralPath $englishDictionarySource -Destination (Join-Path $configDirectory 'decade_en_gloss.tsv')
$translatorSource = Join-Path $artifacts 'downloads\translator-payload-v55'
$translatorDestination = Join-Path $OutputDirectory 'translator'
if (-not (Test-Path -LiteralPath (Join-Path $translatorSource 'offline_translator.py') -PathType Leaf)) {
    throw "Offline translator payload not found: $translatorSource"
}
Copy-Item -LiteralPath $translatorSource -Destination $translatorDestination -Recurse -Force
$translatorScriptSource = Join-Path $root 'src\WinImeNext.Translator\offline_translator.py'
Copy-Item -LiteralPath $translatorScriptSource `
    -Destination (Join-Path $translatorDestination 'offline_translator.py') -Force
$translatorPycache = @(Get-ChildItem -LiteralPath $translatorDestination -Recurse -File -Filter '*.pyc')
if ($translatorPycache.Count -gt 0) {
    throw "Offline translator payload contains generated bytecode: $($translatorPycache[0].FullName)"
}
$translatorBytes = (Get-ChildItem -LiteralPath $translatorDestination -Recurse -File |
    Measure-Object Length -Sum).Sum
if ($translatorBytes -ge 170000000) {
    throw "Offline translator payload is unexpectedly large: $translatorBytes bytes"
}
$translatorLicenseDirectory = Join-Path $OutputDirectory 'licenses\offline-translator'
New-Item -ItemType Directory -Path $translatorLicenseDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\licenses\Helsinki-NLP-opus-mt-zh-en-CC-BY-4.0.txt') `
    -Destination (Join-Path $translatorLicenseDirectory 'CC-BY-4.0.txt') -Force
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\licenses\python-3.13.9-PSF.txt') `
    -Destination (Join-Path $translatorLicenseDirectory 'PYTHON-PSF-LICENSE.txt') -Force
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\licenses\CTranslate2-MIT.txt') `
    -Destination (Join-Path $translatorLicenseDirectory 'CTRANSLATE2-MIT.txt') -Force
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\licenses\SentencePiece-Apache-2.0.txt') `
    -Destination (Join-Path $translatorLicenseDirectory 'SENTENCEPIECE-APACHE-2.0.txt') -Force
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\licenses\Helsinki-NLP-OPUS-MIT.txt') `
    -Destination (Join-Path $translatorLicenseDirectory 'HELSINKI-NLP-OPUS-MIT.txt') -Force
$glossLicenseDirectory = Join-Path $OutputDirectory 'licenses\cc-cedict'
New-Item -ItemType Directory -Path $glossLicenseDirectory | Out-Null
Copy-Item -LiteralPath (Join-Path $artifacts 'downloads\CC-BY-SA-4.0.txt') -Destination (Join-Path $glossLicenseDirectory 'CC-BY-SA-4.0.txt')
Copy-Item -LiteralPath (Join-Path $root 'THIRD-PARTY-NOTICES.md') -Destination (Join-Path $glossLicenseDirectory 'CC-CEDICT-NOTICE.txt')
$fontDirectory = Join-Path $OutputDirectory 'fonts'
New-Item -ItemType Directory -Path $fontDirectory | Out-Null
Get-ChildItem -LiteralPath (Join-Path $root 'src\WinImeNext.Settings\Assets\Fonts') -Filter '*.ttf' |
    ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $fontDirectory }
$licenseDirectory = Join-Path $OutputDirectory 'licenses\fonts'
New-Item -ItemType Directory -Path $licenseDirectory | Out-Null
$fontLicenses = @(
    @{ Source = (Join-Path $artifacts 'downloads\fonts\mashanzheng-OFL.txt'); Name = 'MaShanZheng-OFL.txt' },
    @{ Source = (Join-Path $artifacts 'downloads\fonts\zcoolkuaile-OFL.txt'); Name = 'ZCOOLKuaiLe-OFL.txt' },
    @{ Source = (Join-Path $artifacts 'downloads\fonts\zcoolxiaowei-OFL.txt'); Name = 'ZCOOLXiaoWei-OFL.txt' }
)
foreach ($license in $fontLicenses) {
    if (-not (Test-Path -LiteralPath $license.Source -PathType Leaf)) {
        throw "Font license not found: $($license.Source)"
    }
    Copy-Item -LiteralPath $license.Source -Destination (Join-Path $licenseDirectory $license.Name)
}
Remove-Item -LiteralPath $configSource -Recurse -Force

$dependencies = Join-Path $OutputDirectory 'dependencies'
New-Item -ItemType Directory -Path $dependencies | Out-Null
Copy-Item -LiteralPath $weasel -Destination (Join-Path $dependencies 'weasel-0.18.0.0-installer.exe')
Copy-Item -LiteralPath $rimeIce -Destination (Join-Path $dependencies 'rime-ice-full.zip')
Copy-Item -LiteralPath $rimeWubi -Destination (Join-Path $dependencies 'rime-wubi.zip')
Copy-Item -LiteralPath $rimePinyinSimp -Destination (Join-Path $dependencies 'rime-pinyin-simp.zip')
$wubiLicenseDirectory = Join-Path $OutputDirectory 'licenses\rime-wubi'
New-Item -ItemType Directory -Path $wubiLicenseDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $DownloadsDirectory 'rime-wubi\rime-wubi-master\LICENSE') `
    -Destination (Join-Path $wubiLicenseDirectory 'LGPL-3.0.txt')
Copy-Item -LiteralPath (Join-Path $DownloadsDirectory 'rime-wubi\rime-wubi-master\AUTHORS') `
    -Destination (Join-Path $wubiLicenseDirectory 'AUTHORS.txt')
$pinyinLicenseDirectory = Join-Path $OutputDirectory 'licenses\rime-pinyin-simp'
New-Item -ItemType Directory -Path $pinyinLicenseDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $DownloadsDirectory 'rime-pinyin-simp\rime-pinyin-simp-master\LICENSE') `
    -Destination (Join-Path $pinyinLicenseDirectory 'LICENSE.txt')
$scripts = @('verify-deployment.ps1')
foreach ($name in $scripts) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $OutputDirectory $name)
}
Copy-Item -LiteralPath (Join-Path $root 'THIRD-PARTY-NOTICES.md') -Destination $OutputDirectory
Copy-Item -LiteralPath (Join-Path $root 'DEPLOYMENT.md') -Destination $OutputDirectory
$manifest = [ordered]@{
    product = '十年输入法'
    version = $Version
    builtAt = [DateTimeOffset]::Now.ToString('O')
    runtime = 'win-x64, self-contained .NET 8'
    applicationSha256 = (Get-FileHash -LiteralPath (Join-Path $OutputDirectory '十年输入法.exe') -Algorithm SHA256).Hash
    maintenanceLauncherSha256 = (Get-FileHash -LiteralPath (Join-Path $OutputDirectory '安装十年输入法.exe') -Algorithm SHA256).Hash
    uninstallLauncherSha256 = (Get-FileHash -LiteralPath (Join-Path $OutputDirectory '卸载十年输入法.exe') -Algorithm SHA256).Hash
    profileIconSha256 = (Get-FileHash -LiteralPath $profileIconSource -Algorithm SHA256).Hash
    trayIconSha256 = (Get-FileHash -LiteralPath $trayIconSource -Algorithm SHA256).Hash
    modeIcons = @($modeIconSources | ForEach-Object {
        [ordered]@{ name = (Split-Path -Leaf $_); sha256 = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash }
    })
    modeBridgeSha256 = (Get-FileHash -LiteralPath $modeBridgeSource -Algorithm SHA256).Hash
    englishGlossSha256 = (Get-FileHash -LiteralPath $englishGlossSource -Algorithm SHA256).Hash
    englishDataSourceSha256 = (Get-FileHash -LiteralPath $englishDataSource -Algorithm SHA256).Hash
    englishCommitSha256 = (Get-FileHash -LiteralPath $englishCommitSource -Algorithm SHA256).Hash
    englishPhraseSha256 = (Get-FileHash -LiteralPath $englishPhraseSource -Algorithm SHA256).Hash
    englishPhraseDataSha256 = (Get-FileHash -LiteralPath $englishPhraseData -Algorithm SHA256).Hash
    englishDictionarySha256 = (Get-FileHash -LiteralPath $englishDictionarySource -Algorithm SHA256).Hash
    translatorFiles = @(Get-ChildItem -LiteralPath $translatorDestination -Recurse -File |
        ForEach-Object {
            [ordered]@{
                path = $_.FullName.Substring($translatorDestination.Length + 1).Replace('\', '/')
                bytes = $_.Length
                sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
            }
        })
    translatorBytes = (Get-ChildItem -LiteralPath $translatorDestination -Recurse -File |
        Measure-Object Length -Sum).Sum
    bundledFonts = @(Get-ChildItem -LiteralPath $fontDirectory -Filter '*.ttf' |
        ForEach-Object { [ordered]@{ name = $_.Name; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash } })
    weaselInstallerSha256 = $expectedWeasel
    rimeIceArchiveSha256 = $expectedRimeIce
    rimeWubiArchiveSha256 = $expectedRimeWubi
    rimePinyinSimpArchiveSha256 = $expectedRimePinyinSimp
}
$manifest | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $OutputDirectory 'release-manifest.json') -Encoding UTF8
$manifestPath = Join-Path $OutputDirectory 'release-manifest.json'
[IO.File]::WriteAllText(
    $manifestPath,
    (Get-Content -LiteralPath $manifestPath -Raw),
    [Text.UTF8Encoding]::new($true))

$archive = Join-Path $artifacts "publish\DecadeIME-v$Version-win-x64.zip"
if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($OutputDirectory, $archive)
$exeInfo = Get-Item -LiteralPath (Join-Path $OutputDirectory '十年输入法.exe')
$zipInfo = Get-Item -LiteralPath $archive
$packageBytes = (Get-ChildItem -LiteralPath $OutputDirectory -Recurse -File |
    Measure-Object Length -Sum).Sum
if ($packageBytes -ge 300000000) {
    throw "Release directory exceeds the 300,000,000-byte packaging budget: $packageBytes bytes"
}
Write-Host "output=$OutputDirectory"
Write-Host "packageBytes=$packageBytes"
Write-Host "translatorBytes=$translatorBytes"
Write-Host "archive=$archive"
Write-Host "exeBytes=$($exeInfo.Length)"
Write-Host "archiveBytes=$($zipInfo.Length)"
Write-Host "exeSha256=$($manifest.applicationSha256)"
Write-Host "archiveSha256=$((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash)"
