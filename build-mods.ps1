param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$OutputDir = (Join-Path $PSScriptRoot 'releases/SFM-MoreActions-v1.11.0')
)
$ErrorActionPreference = 'Stop'
$gameRoot = (Resolve-Path -LiteralPath $GameDir).Path
$destination = [IO.Path]::GetFullPath($OutputDir)
if ((Test-Path -LiteralPath $destination) -or (Test-Path -LiteralPath ($destination + '.zip'))) { throw 'Use a new output directory to preserve prior packages.' }
foreach ($project in @('mmd/Plugin/VmdProbe.csproj','npc-spectators/Plugin/SFM.NpcSpectators.csproj')) {
    & dotnet build (Join-Path $PSScriptRoot $project) -c Release "-p:GameDir=$gameRoot"
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $project" }
}
$files = @(
    @{source='more-actions/Plugin/bin/Release/net6.0/SFM.MoreActions.dll';target='BepInEx/plugins/SFMMoreActions/SFM.MoreActions.dll'},
    @{source='mmd/Plugin/bin/Release/net6.0/SFM.VmdProbe.dll';target='BepInEx/plugins/SFMVmdProbe/SFM.VmdProbe.dll'},
    @{source='npc-spectators/Plugin/bin/Release/net6.0/SFM.NpcSpectators.dll';target='BepInEx/plugins/SFMNpcSpectators/SFM.NpcSpectators.dll'},
    @{source='shared/body-bones.json';target='BepInEx/plugins/SFMMoreActions/body-bones.json'},
    @{source='more-actions/README.md';target='BepInEx/plugins/SFMMoreActions/README.md'},
    @{source='mmd/README.md';target='BepInEx/plugins/SFMVmdProbe/README.md'},
    @{source='npc-spectators/README.md';target='BepInEx/plugins/SFMNpcSpectators/README.md'}
)
$docs = @{
    'SFMMoreActions' = @('more-actions/README.zh-CN.md','more-actions/README.en.md',
        'more-actions/EXPRESSIONS.zh-CN.md','more-actions/EXPRESSIONS.en.md',
        'more-actions/API.zh-CN.md','more-actions/API.en.md','more-actions/PLAYBACK-FLOW.zh-CN.md',
        'THIRD_PARTY_NOTICES.md','shared/动作事件说明.zh-CN.md','shared/原版音效名称.txt')
    'SFMVmdProbe' = @('mmd/README.zh-CN.md','mmd/README.en.md')
    'SFMNpcSpectators' = @('npc-spectators/README.zh-CN.md','npc-spectators/README.en.md')
}
foreach ($plugin in ($docs.Keys | Sort-Object)) {
    foreach ($source in $docs[$plugin]) {
        $name = [IO.Path]::GetFileName($source) -replace '^README\.', 'Guide.'
        $files += @{source=$source;target="BepInEx/plugins/$plugin/Docs/$name"}
    }
}
$targets = @{}
foreach ($file in $files) {
    $source = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $file.source))
    $targets[$source] = Join-Path $destination $file.target
}
foreach ($file in $files) {
    $source = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $file.source))
    $target = $targets[$source]
    $targetFolder = [IO.Path]::GetDirectoryName($target)
    New-Item -ItemType Directory -Path $targetFolder -Force | Out-Null
    if ($source.EndsWith('.md')) {
        $content = [regex]::Replace([IO.File]::ReadAllText($source), '\]\((?<path>[^#()\r\n]+)(?<anchor>#[^)]*)?\)', {
            param($match)
            $link = $match.Groups['path'].Value
            if ([Uri]::IsWellFormedUriString($link, [UriKind]::Absolute)) { return $match.Value }
            $linkSource = [IO.Path]::GetFullPath([Uri]::UnescapeDataString($link), [IO.Path]::GetDirectoryName($source))
            $linkTarget = $targets[$linkSource]
            if (-not $linkTarget) { throw "Missing packaged link target: $link in $source" }
            $relative = [IO.Path]::GetRelativePath($targetFolder, $linkTarget).Replace('\','/')
            return '](' + $relative + $match.Groups['anchor'].Value + ')'
        })
        [IO.File]::WriteAllText($target,$content)
    }
    else {
        Copy-Item -LiteralPath $source -Destination $target
    }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-mods.ps1') -Destination $destination
$files | ForEach-Object {
    $path = Join-Path $destination $_.target
    [pscustomobject]@{file=$_.target;sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash;bytes=(Get-Item -LiteralPath $path).Length;preserveExisting=[bool]$_.preserveExisting}
} | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $destination 'files.sha256.json') -Encoding utf8
Compress-Archive -LiteralPath (Join-Path $destination 'BepInEx') -DestinationPath ($destination + '.zip')
Write-Output "Generated: $destination.zip"
