param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$OutputDir = (Join-Path $PSScriptRoot 'releases/SFM-MoreActions-v1.11.0'),
    [string]$MmdGroundContactPlans
)
$ErrorActionPreference = 'Stop'
$gameRoot = (Resolve-Path -LiteralPath $GameDir).Path
$destination = [IO.Path]::GetFullPath($OutputDir)
if ((Test-Path -LiteralPath $destination) -or (Test-Path -LiteralPath ($destination + '.zip'))) { throw 'Use a new output directory to preserve prior packages.' }
$planDirectory = ''
if ($MmdGroundContactPlans) {
    $planDirectory = (Resolve-Path -LiteralPath $MmdGroundContactPlans).Path
    if (-not (Get-ChildItem -LiteralPath $planDirectory -File -Filter '*.bin')) {
        throw 'The MMD ground contact plan directory contains no plans.'
    }
}
foreach ($project in @('mmd/Plugin/VmdProbe.csproj','npc-spectators/Plugin/SFM.NpcSpectators.csproj')) {
    $buildOptions = @("-p:GameDir=$gameRoot")
    if ($project -eq 'mmd/Plugin/VmdProbe.csproj') { $buildOptions += "-p:MmdGroundContactPlans=$planDirectory" }
    & dotnet build (Join-Path $PSScriptRoot $project) -c Release @buildOptions
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $project" }
}
$files = @(
    @{source='more-actions/Plugin/bin/Release/net6.0/SFM.MoreActions.dll';target='BepInEx/plugins/SFMMoreActions/SFM.MoreActions.dll'},
    @{source='mmd/Plugin/bin/Release/net6.0/SFM.VmdProbe.dll';target='BepInEx/plugins/SFMVmdProbe/SFM.VmdProbe.dll'},
    @{source='npc-spectators/Plugin/bin/Release/net6.0/SFM.NpcSpectators.dll';target='BepInEx/plugins/SFMNpcSpectators/SFM.NpcSpectators.dll'},
    @{source='shared/body-bones.json';target='BepInEx/plugins/SFMMoreActions/body-bones.json'},
    @{source='THIRD_PARTY_NOTICES.md';target='BepInEx/plugins/SFMVmdProbe/THIRD_PARTY_NOTICES.md'},
    @{source='THIRD_PARTY_NOTICES.md';target='BepInEx/plugins/SFMMoreActions/THIRD_PARTY_NOTICES.md'},
    @{source='mmd/README.zh-CN.md';target='BepInEx/plugins/SFMVmdProbe/README.zh-CN.md'},
    @{source='more-actions/README.zh-CN.md';target='BepInEx/plugins/SFMMoreActions/README.zh-CN.md'},
    @{source='npc-spectators/README.md';target='BepInEx/plugins/SFMNpcSpectators/README.zh-CN.md'},
    @{source='mmd/README.en.md';target='BepInEx/plugins/SFMVmdProbe/README.en.md'},
    @{source='more-actions/README.en.md';target='BepInEx/plugins/SFMMoreActions/README.en.md'},
    @{source='more-actions/EXPRESSIONS.zh-CN.md';target='BepInEx/plugins/SFMMoreActions/EXPRESSIONS.zh-CN.md'},
    @{source='more-actions/EXPRESSIONS.en.md';target='BepInEx/plugins/SFMMoreActions/EXPRESSIONS.en.md'},
    @{source='npc-spectators/README.en.md';target='BepInEx/plugins/SFMNpcSpectators/README.en.md'},
    @{source='more-actions/API.zh-CN.md';target='BepInEx/plugins/SFMMoreActions/API.zh-CN.md'},
    @{source='more-actions/API.en.md';target='BepInEx/plugins/SFMMoreActions/API.en.md'},
    @{source='more-actions/PLAYBACK-FLOW.zh-CN.md';target='BepInEx/plugins/SFMMoreActions/PLAYBACK-FLOW.zh-CN.md'}
)
foreach ($folder in @('SFMMoreActions','SFMVmdProbe')) {
    foreach ($name in @('动作事件说明.zh-CN.md','原版音效名称.txt')) {
        $files += @{source="shared/$name";target="BepInEx/plugins/$folder/$name"}
    }
}
foreach ($file in $files) {
    $target = Join-Path $destination $file.target
    New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($target)) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file.source) -Destination $target
    if ($file.target.EndsWith('/README.zh-CN.md') -or $file.target.EndsWith('/README.en.md')) {
        $content = [IO.File]::ReadAllText($target).Replace('../shared/','').Replace('../more-actions/','../SFMMoreActions/').Replace('(../mmd/README.zh-CN.md','(../SFMVmdProbe/README.zh-CN.md').Replace('(../mmd/README.en.md','(../SFMVmdProbe/README.en.md').Replace('(../THIRD_PARTY_NOTICES.md)','(THIRD_PARTY_NOTICES.md)')
        if ($file.target -eq 'BepInEx/plugins/SFMNpcSpectators/README.en.md') {
            $content = $content.Replace('(README.md)','(README.zh-CN.md)')
        }
        [IO.File]::WriteAllText($target,$content)
    }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'install-mods.ps1') -Destination $destination
$files | ForEach-Object {
    $path = Join-Path $destination $_.target
    [pscustomobject]@{file=$_.target;sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash;bytes=(Get-Item -LiteralPath $path).Length;preserveExisting=[bool]$_.preserveExisting}
} | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $destination 'files.sha256.json') -Encoding utf8
Compress-Archive -LiteralPath (Join-Path $destination 'BepInEx') -DestinationPath ($destination + '.zip')
Write-Output "Generated: $destination.zip"
