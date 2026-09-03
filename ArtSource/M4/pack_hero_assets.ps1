[CmdletBinding()]
param([ValidatePattern('^v[0-9]+(?:\.[0-9]+)*$')][string]$Version = 'v1')

$ErrorActionPreference = 'Stop'
$env:TEMP = 'E:\CodexTemp'
$env:TMP = 'E:\CodexTemp'
$assetProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$deliveryRoot = Join-Path $assetProject 'Distribution\M4'
if ([IO.Path]::GetPathRoot($assetProject) -ine 'E:\') { throw 'M4 artifact generation requires the E: workspace.' }
New-Item -ItemType Directory -Path $deliveryRoot -Force | Out-Null
$archivePath = Join-Path $deliveryRoot ("EchoVault_M4_HeroAssets_{0}.zip" -f $Version)
if (Test-Path -LiteralPath $archivePath) { throw 'Preserve the previous delivery; choose a new version or explicitly archive it first.' }
$entries = [Collections.Generic.List[object]]::new()

# 기존 파일은 변경하지 않고 확인된 입력과 ZIP 내부 상대 경로를 등록합니다.
function Add-M4Entry([string]$SourcePath, [string]$ArchiveName) {
    if (-not (Test-Path -LiteralPath $SourcePath -PathType Leaf)) { throw "Missing M4 delivery input: $SourcePath" }
    $entries.Add([pscustomobject]@{source=$SourcePath;entry=$ArchiveName.Replace('\','/')})
}

# 검수된 M4 폴더만 열거하고 Library와 임시 산출물은 배포에서 제외합니다.
function Add-M4Directory([string]$RelativePath, [string]$ArchiveRoot) {
    $directory = Join-Path $assetProject $RelativePath
    Get-ChildItem -LiteralPath $directory -Recurse -File | ForEach-Object {
        $relative = [IO.Path]::GetRelativePath($directory, $_.FullName)
        Add-M4Entry $_.FullName (Join-Path $ArchiveRoot $relative)
    }
}

Add-M4Directory 'ArtSource\M4\Portable' 'FBX'
Add-M4Directory 'Assets\Game\Art\M4' 'Unity\Assets\Game\Art\M4'
Add-M4Directory 'Assets\Game\Resources\HeroAssets\M4' 'Unity\Assets\Game\Resources\HeroAssets\M4'
foreach ($relative in @(
    'Assets\Game\Art\M4.meta',
    'Assets\Game\Resources\HeroAssets\M4.meta',
    'Assets\Game\Editor\M4HeroModelPostprocessor.cs',
    'Assets\Game\Editor\M4HeroModelPostprocessor.cs.meta',
    'Assets\Game\Scenes\M4_HeroAssetGallery.unity',
    'Assets\Game\Scenes\M4_HeroAssetGallery.unity.meta'
)) { Add-M4Entry (Join-Path $assetProject $relative) (Join-Path 'Unity' $relative) }
if (($entries.entry | Sort-Object -Unique).Count -ne $entries.Count) { throw 'Duplicate M4 archive entry.' }

$archive = [IO.Compression.ZipFile]::Open($archivePath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $entries) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.source, $entry.entry,
            [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose() }

$files = foreach ($entry in $entries) {
    [ordered]@{path=$entry.entry;bytes=(Get-Item -LiteralPath $entry.source).Length;
        sha256=(Get-FileHash -LiteralPath $entry.source -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$receipt = [ordered]@{
    schemaVersion=1; collection='ECHO VAULT M4'; version=$Version; generatedAtUtc=[DateTime]::UtcNow.ToString('o');
    archive=[IO.Path]::GetFileName($archivePath); bytes=(Get-Item -LiteralPath $archivePath).Length;
    sha256=(Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant();
    fileCount=$entries.Count; files=@($files)
}
$receipt | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath ($archivePath + '.json') -Encoding utf8
[pscustomobject]$receipt | Select-Object archive,bytes,sha256,fileCount | ConvertTo-Json
