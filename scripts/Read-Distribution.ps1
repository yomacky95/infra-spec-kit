#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Candidates)
$ErrorActionPreference = 'Stop'
$feed = (Resolve-Path -LiteralPath $Candidates).Path
$manifest = Get-Content -LiteralPath "$feed/manifest.json" -Raw | ConvertFrom-Json -AsHashtable
$version = $manifest.version
$rids = 'linux-x64','linux-arm64','win-x64','win-arm64','osx-x64','osx-arm64'
if ($version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+\z' -or $manifest.commit -cnotmatch '^[0-9a-f]{40}\z' -or
    $manifest.runtimes.Count -ne $rids.Count -or ($rids | Where-Object { !$manifest.runtimes[$_] })) {
    throw 'Invalid distribution manifest.'
}
$names = @('manifest.json', "infraspeckit.$version.nupkg") +
    @($rids | ForEach-Object { "infraspeckit-$version-$_.zip" })
$hashes = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
foreach ($line in Get-Content -LiteralPath "$feed/SHA256SUMS") {
    if ($line -cnotmatch '^([0-9a-f]{64})  ([a-z0-9.-]+)$' -or $hashes.ContainsKey($Matches[2])) {
        throw 'Invalid checksum list.'
    }
    $hashes[$Matches[2]] = $Matches[1]
}
foreach ($name in $names) {
    if (!$hashes[$name] -or (Get-FileHash -LiteralPath "$feed/$name").Hash -ne $hashes[$name]) {
        throw "Checksum failure for $name."
    }
}
if ($hashes.Count -ne $names.Count) { throw 'Incomplete distribution.' }
$files = @(Get-ChildItem -LiteralPath $feed -Force)
if ($files.Count -ne $names.Count + 1 -or
    ($files | Where-Object { $_.PSIsContainer -or $_.LinkType -or $_.Length -eq 0 -or
        ($_.Name -cne 'SHA256SUMS' -and $_.Name -cnotin $names) })) {
    throw 'Unexpected distribution contents.'
}
return $manifest
