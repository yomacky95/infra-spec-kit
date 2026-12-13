#requires -Version 7.0
# Runs without GitHub or NuGet credentials. Also exercise real files when -Candidates is supplied.
[CmdletBinding()]
param([string]$Candidates)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Release.ps1"

function Assert-Rejected([scriptblock]$Check, [string]$Reason) {
    try { & $Check }
    catch {
        if ($_.Exception.Message -notlike "$Reason*") { throw }
        return
    }
    throw "Expected rejection: $Reason"
}

$repo = 'yomacky95/infra-spec-kit'
$commit = 'a' * 40
$run = @{
    id = 123
    path = '.github/workflows/ci.yml'
    event = 'workflow_dispatch'
    head_repository = @{ full_name = $repo }
    head_branch = 'main'
    head_sha = $commit
    status = 'completed'
    conclusion = 'success'
    run_attempt = 1
}
$asset = @{ id = 456; name = 'infraspeckit-candidates'; expired = $false; digest = 'sha256:' + ('0' * 64) }
Assert-ReleaseSource $run $asset $repo $commit '123'
foreach ($field in $run.Keys) {
    $invalid = $run.Clone()
    $invalid[$field] = 'other'
    Assert-Rejected { Assert-ReleaseSource $invalid $asset $repo $commit '123' } 'Use a fresh'
}
foreach ($field in $asset.Keys) {
    $invalid = $asset.Clone()
    $invalid[$field] = 'other'
    Assert-Rejected { Assert-ReleaseSource $run $invalid $repo $commit '123' } 'Missing, expired'
}
Assert-Publication public 123 123 $commit $commit
Assert-Rejected { Assert-Publication private 123 123 $commit $commit } 'Publication requires'
Assert-Rejected { Assert-Publication public '' 123 $commit $commit } 'Publication requires'
Assert-Rejected { Assert-Publication public '' '' $commit $commit } 'Publication requires'
Assert-Rejected { Assert-Publication public 124 123 $commit $commit } 'Publication requires'
Assert-Rejected { Assert-Publication public 123 123 ('b' * 40) $commit } 'Publication requires'

$version = ([xml](Get-Content -Raw "$PSScriptRoot/../Directory.Build.props")).Project.PropertyGroup.Version
$tag = "v$version"
$manifest = @{ version = $version; commit = $commit }
$changelog = Get-Content -Raw "$PSScriptRoot/../CHANGELOG.md"
$notes = Get-ReleaseNotes $manifest $commit $tag ($changelog + "`n## Previous`nOld version")
if (!$notes -or $notes.Contains('Old version') -or $notes.Contains('](docs/')) { throw 'Unexpected release notes.' }
Assert-Rejected { Get-ReleaseNotes $manifest $commit "$tag-rc" $changelog } 'Mismatch'
Assert-Rejected { Get-ReleaseNotes $manifest ('b' * 40) $tag $changelog } 'Mismatch'
Assert-Rejected { Get-ReleaseNotes $manifest $commit $tag '# Missing section' } 'Expected exactly'
Assert-Rejected { Get-ReleaseNotes $manifest $commit $tag ($changelog + [Environment]::NewLine + $changelog) } 'Expected exactly'

# Build tiny local fixtures so invalid archives are rejected before any binary is executed.
$temp = [IO.Directory]::CreateTempSubdirectory('isk-release-')
try {
    $feed = $temp.FullName
    $manifest.runtimes = @{}
    foreach ($rid in 'win-x64','win-arm64','linux-x64','linux-arm64','osx-x64','osx-arm64') {
        $manifest.runtimes[$rid] = '10.0.0'
        Set-Content -LiteralPath "$feed/infraspeckit-$version-$rid.zip" -Value 'example'
    }
    $manifest | ConvertTo-Json | Set-Content -LiteralPath "$feed/manifest.json"
    $package = "$feed/infraspeckit.$version.nupkg"
    Set-Content -LiteralPath $package -Value 'example'
    $lines = foreach ($file in Get-ChildItem -LiteralPath $feed) {
        "$((Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant())  $($file.Name)"
    }
    $checks = "$feed/SHA256SUMS"
    $verify = { & "$PSScriptRoot/Read-Distribution.ps1" -Candidates $feed }
    $lines | Set-Content -LiteralPath $checks
    $null = & $verify
    Add-Content -LiteralPath $checks -Value $lines[0]
    Assert-Rejected $verify 'Invalid checksum list'
    $lines | Set-Content -LiteralPath $checks
    Set-Content -LiteralPath "$feed/unexpected.zip" -Value 'extra'
    Assert-Rejected $verify 'Unexpected distribution'
    Set-Content -LiteralPath $package -Value 'tampered'
    Assert-Rejected $verify 'Checksum failure'
    $manifest.runtimes.Remove('win-x64')
    $manifest | ConvertTo-Json | Set-Content -LiteralPath "$feed/manifest.json"
    Assert-Rejected $verify 'Invalid distribution manifest'
} finally { $temp.Delete($true) }

if ($Candidates) {
    $verified = & "$PSScriptRoot/Read-Distribution.ps1" -Candidates $Candidates
    $head = git -C "$PSScriptRoot/.." rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Missing HEAD.' }
    $null = Get-ReleaseNotes $verified $head $tag $changelog
    Write-Host "Verified $tag against HEAD, CHANGELOG and distribution checksums."
}
Write-Host 'Release source, approval and release notes checks passed.'
