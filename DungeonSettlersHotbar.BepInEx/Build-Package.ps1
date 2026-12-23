#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$GameDir)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'DungeonSettlersHotbar.BepInEx.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$name = "Extended-Hotbar-BepInEx-$version"
$destination = Join-Path $PSScriptRoot "dist\$name"
$archive = "$destination.zip"
if ((Test-Path -LiteralPath $destination) -or (Test-Path -LiteralPath $archive)) {
    throw 'Output exists. Keep previous packages; use a new version for a new package.'
}
dotnet build $project -c Release "-p:GameDir=$GameDir" -p:TreatWarningsAsErrors=true
if ($LASTEXITCODE -ne 0) { throw 'BepInEx build failed; no package created.' }
# GameBaseline.txt lists what the hotbar expects of the game. After a change of a patch or a used enum value write it again:
# Tools/GameBaseline, "write" instead of "same".
$tool = Join-Path ([IO.Path]::GetTempPath()) ('hotbar-baseline-' + [guid]::NewGuid().ToString('N'))
try {
    dotnet build (Join-Path $PSScriptRoot '..\Tools\GameBaseline\GameBaseline.csproj') -c Release -o $tool "-p:GameDir=$GameDir" -v q
    if ($LASTEXITCODE -ne 0) { throw 'The game baseline tool did not build; no package created.' }
    $sources = @((Join-Path $PSScriptRoot '..\DungeonSettlers10Slots'), $PSScriptRoot, (Join-Path $PSScriptRoot '..\Shared')) -join ';'
    & (Join-Path $tool 'GameBaseline.exe') same $GameDir (Join-Path $PSScriptRoot 'GameBaseline.txt') `
        (Join-Path $PSScriptRoot 'bin\Release\net6.0\DungeonSettlersHotbar.BepInEx.dll') "$sources;-MelonEntry.cs;+KeyInputType:12005-12110"
    if ($LASTEXITCODE -ne 0) { throw 'GameBaseline.txt is out of date; no package created.' }
} finally { if (Test-Path -LiteralPath $tool) { Remove-Item -LiteralPath $tool -Recurse -Force } }
dotnet run --project (Join-Path $PSScriptRoot '..\tests\Hotbar.Tests\Hotbar.Tests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed; no package created.' }
$dll = Join-Path $PSScriptRoot 'bin\Release\net6.0\DungeonSettlersHotbar.BepInEx.dll'
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Name -ne 'DungeonSettlersHotbar.BepInEx' -or
    [Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion -ne $version) {
    throw 'Unexpected plugin identity/version.'
}
# A local build path (for example a debug-file path) would reveal the builder's user folder.
$dllText = [Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes($dll))
if ($dllText -match '(?i):\\Users\\|:\x00\\\x00U\x00s\x00e\x00r\x00s\x00') {
    throw 'The DLL contains a local user path; no package created. See PathMap in Directory.Build.props.'
}
$shared = Join-Path $PSScriptRoot '..\DungeonSettlers10Slots'
$plugin = 'BepInEx/plugins/ExtendedHotbar'
$files = [ordered]@{
    "$plugin/DungeonSettlersHotbar.BepInEx.dll" = $dll
    "$plugin/DungeonSettlers10SlotsAssets/SkillFrame__sharedassets0_mod_4898.png" = (Join-Path $shared 'Assets\SkillFrame__sharedassets0_mod_4898.png')
    "$plugin/DungeonSettlers10SlotsAssets/NOTICE.txt" = (Join-Path $PSScriptRoot '..\Assets\NOTICE.txt')
    'README.md' = (Join-Path $PSScriptRoot 'README.md')
    'LICENSE' = (Join-Path $PSScriptRoot '..\LICENSE')
    'LICENSING.txt' = (Join-Path $PSScriptRoot 'LICENSING.txt')
    'THIRD_PARTY_NOTICES.txt' = (Join-Path $PSScriptRoot 'THIRD_PARTY_NOTICES.txt')
}
foreach ($source in $files.Values) {
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw "Missing package input: $source" }
}
foreach ($file in $files.GetEnumerator()) {
    $target = Join-Path $destination $file.Key
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $file.Value -Destination $target
}
[IO.Compression.ZipFile]::CreateFromDirectory($destination, $archive)
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    if (Compare-Object @($files.Keys | Sort-Object) @($zip.Entries.FullName | Sort-Object)) { throw 'Unexpected ZIP contents.' }
    foreach ($file in $files.GetEnumerator()) {
        $stream = $zip.GetEntry($file.Key).Open()
        try { $actual = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
        if ($actual -ne (Get-FileHash -LiteralPath $file.Value -Algorithm SHA256).Hash) { throw "ZIP hash mismatch: $($file.Key)" }
    }
} finally { $zip.Dispose() }
"$((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash)  $name.zip" |
    Set-Content -LiteralPath "$archive.sha256.txt" -Encoding ascii
Write-Output $archive

# The package for the Dungeon Settlers Modded loader (its docs/MODDING.md, sections 8 and 9): one folder
# <id>/ with mod.json, the plugin's files and the license texts. mod.json lists every file's sha256 under
# platforms.any.files (the loader's key for BepInEx plugins). The entries carry one fixed time, so the
# same files give the same zip.
function Assert-NoLocalPath([byte[]]$Bytes, [string]$Artifact) {
    foreach ($encoding in @([Text.Encoding]::Latin1, [Text.Encoding]::Unicode)) {
        if ($encoding.GetString($Bytes).IndexOf(':\Users\', [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "Local user path found in loader package file: $Artifact"
        }
    }
}
$loaderId = 'extended-hotbar'
$loaderArchive = Join-Path $PSScriptRoot "dist\$loaderId-$version.zip"
if (Test-Path -LiteralPath $loaderArchive) { throw 'Loader output exists. Keep previous packages; use a new version for a new package.' }
$gameBuild = [regex]::Match((Get-Content -LiteralPath (Join-Path $shared 'DungeonSettlers10SlotsMod.cs') -Raw), 'Steam build (\d+)').Groups[1].Value
if (-not $gameBuild) { throw 'Game build not found in DungeonSettlers10SlotsMod.cs.' }
$loaderEntries = [ordered]@{}
foreach ($key in ($files.Keys | Sort-Object)) {
    if ($key -eq 'README.md') { continue } # Describes the manual install; the loader installs by itself.
    $relative = if ($key.StartsWith("$plugin/", [StringComparison]::Ordinal)) { $key.Substring($plugin.Length + 1) } else { $key }
    $loaderEntries[$relative] = [IO.File]::ReadAllBytes($files[$key])
}
$loaderHashes = [ordered]@{}
foreach ($entry in $loaderEntries.GetEnumerator()) {
    Assert-NoLocalPath $entry.Value "$loaderId/$($entry.Key)"
    $loaderHashes[$entry.Key] = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($entry.Value)).ToLowerInvariant()
}
$manifest = [ordered]@{
    id = $loaderId; name = 'Extended Hotbar'; version = $version; author = 'Fre-yin'; kind = 'bepinex'
    scope = 'gameplay'; save_dependent = $true; game_builds = @($gameBuild)
    platforms = [ordered]@{ any = [ordered]@{ files = $loaderHashes } }
}
$manifestBytes = [Text.UTF8Encoding]::new($false).GetBytes(($manifest | ConvertTo-Json -Depth 6) + "`n")
Assert-NoLocalPath $manifestBytes "$loaderId/mod.json"
$stamp = [DateTimeOffset]::new(2026, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
$stream = [IO.File]::Open($loaderArchive, [IO.FileMode]::CreateNew)
try {
    $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $all = @(@{ Name = 'mod.json'; Bytes = $manifestBytes })
        foreach ($entry in $loaderEntries.GetEnumerator()) { $all += @{ Name = $entry.Key; Bytes = $entry.Value } }
        foreach ($entry in $all) {
            $item = $zip.CreateEntry("$loaderId/$($entry.Name)", [IO.Compression.CompressionLevel]::Optimal)
            $item.LastWriteTime = $stamp
            $writer = $item.Open()
            try { $writer.Write($entry.Bytes, 0, $entry.Bytes.Length) } finally { $writer.Dispose() }
        }
    } finally { $zip.Dispose() }
} finally { $stream.Dispose() }
$zip = [IO.Compression.ZipFile]::OpenRead($loaderArchive)
try {
    $expected = @("$loaderId/mod.json") + @($loaderHashes.Keys | ForEach-Object { "$loaderId/$_" })
    if (Compare-Object @($expected | Sort-Object) @($zip.Entries.FullName | Sort-Object)) { throw 'Unexpected loader ZIP contents.' }
    foreach ($entry in $loaderHashes.GetEnumerator()) {
        $reader = $zip.GetEntry("$loaderId/$($entry.Key)").Open()
        try { $actual = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($reader)).ToLowerInvariant() }
        finally { $reader.Dispose() }
        if ($actual -ne $entry.Value) { throw "Loader ZIP hash mismatch: $($entry.Key)" }
    }
} finally { $zip.Dispose() }
"$((Get-FileHash -LiteralPath $loaderArchive -Algorithm SHA256).Hash)  $loaderId-$version.zip" |
    Set-Content -LiteralPath "$loaderArchive.sha256.txt" -Encoding ascii
Write-Output $loaderArchive
