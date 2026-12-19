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
$version = Get-ReleaseVersion
$tag = "v$version"
$ref = "refs/tags/$tag"
foreach ($mode in 'check','preview','nuget','github') {
    Assert-ReleaseSource $repo push $ref $commit $tag $mode
    Assert-Rejected { Assert-ReleaseSource $repo push refs/heads/main $commit $tag $mode } 'Use a new tag'
    Assert-Rejected { Assert-ReleaseSource $repo push "$ref-beta" $commit $tag $mode } 'Use a new tag'
    Assert-Rejected { Assert-ReleaseSource $repo pull_request $ref $commit $tag $mode } 'Use a new tag'
    Assert-Rejected { Assert-ReleaseSource $repo workflow_dispatch $ref $commit $tag $mode } 'Use a new tag'
    if ($mode -in 'check','preview') {
        Assert-ReleaseSource $repo workflow_dispatch refs/heads/main $commit $tag $mode
    } else {
        Assert-Rejected { Assert-ReleaseSource $repo workflow_dispatch refs/heads/main $commit $tag $mode } 'Use a new tag'
    }
}
foreach ($invalid in 'v1.0','v01.2.3','v1.2.3-beta','v1.2.3+extra',"v1.2.3`n") {
    Assert-Rejected { Assert-ReleaseSource $repo push "refs/tags/$invalid" $commit $invalid preview } 'Invalid release'
}
Assert-Rejected { Assert-ReleaseSource fork push $ref $commit $tag preview } 'Invalid release'
Assert-Rejected { Assert-ReleaseSource $repo push $ref bad $tag preview } 'Invalid release'

$asset = @{
    name = 'infraspeckit-candidates'
    id = 456
    expired = $false
    digest = 'sha256:' + ('0' * 64)
    workflow_run = @{ id = 123; head_sha = $commit }
}
Assert-ReleaseArtifact $asset 456 123 $commit
foreach ($field in $asset.Keys) {
    $invalid = $asset.Clone()
    $invalid[$field] = 'other'
    Assert-Rejected { Assert-ReleaseArtifact $invalid 456 123 $commit } 'Expected the original'
}
Assert-Rejected { Assert-ReleaseArtifact $asset 457 123 $commit } 'Expected the original'
Assert-Rejected { Assert-ReleaseArtifact $asset 456 124 $commit } 'Expected the original'
Assert-Rejected { Assert-ReleaseArtifact $asset 456 123 ('b' * 40) } 'Expected the original'

$targets = @(@{ name = 'nuget'; id = 1 }, @{ name = 'github-release'; id = 2 })
$reviews = @(@{ state = 'approved'; environments = $targets })
foreach ($target in $targets) {
    $name = $target.name
    $protected = $target.Clone()
    $protected.protection_rules = @(@{ type = 'required_reviewers'; reviewers = @(@{ type = 'User' }) })
    Assert-Publication public $name $protected $reviews
    Assert-Rejected { Assert-Publication private $name $protected $reviews } 'Publication requires'
    Assert-Rejected { Assert-Publication public $name $target $reviews } 'Publication requires'
    Assert-Rejected { Assert-Publication public $name $protected @() } 'Publication requires'
    Assert-Rejected { Assert-Publication public $name $protected @{ state = 'rejected'; environments = $targets } } 'Publication requires'
    $other = $targets | Where-Object name -ne $name
    Assert-Rejected { Assert-Publication public $name $protected @{ state = 'approved'; environments = @($other) } } 'Publication requires'
    $protected.id = 3
    Assert-Rejected { Assert-Publication public $name $protected $reviews } 'Publication requires'
}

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
    $archive = "$feed/infraspeckit-$version-linux-arm64.zip"
    Set-Content -LiteralPath $archive -Value 'tampered'
    Assert-Rejected $verify 'Checksum failure for infraspeckit-'
    Set-Content -LiteralPath $archive -Value 'example'
    $null = & $verify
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
    $preview = Get-ReleaseNotes $verified $head $tag $changelog
    Write-Host "Distribution preview for $tag ($head)"
    Get-Content -LiteralPath "$Candidates/SHA256SUMS" | Write-Host
    Write-Host $preview
    Write-Host "Verified $tag against HEAD, CHANGELOG and distribution checksums."
}
Write-Host 'Release source, approval and release notes checks passed.'
