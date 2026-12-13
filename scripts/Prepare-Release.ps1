#requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('check','preview','nuget','github')][string]$Mode)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Release.ps1"

function Read-GitHub([string]$Path) {
    $json = gh api $Path
    if ($LASTEXITCODE) { throw 'GitHub API request failed.' }
    return ($json | ConvertFrom-Json)
}

$repo = $env:GITHUB_REPOSITORY
$commit = $env:GITHUB_SHA
$tag = "v$(Get-ReleaseVersion)"
Assert-ReleaseSource $repo $env:GITHUB_EVENT_NAME $env:GITHUB_REF $commit $tag $Mode
$head = git rev-parse --verify HEAD
if ($LASTEXITCODE -or $head -cne $commit) { throw 'Checkout does not match the triggering commit.' }
if ($env:GITHUB_EVENT_NAME -ceq 'push') {
    $tagCommit = git rev-parse --verify "refs/tags/$tag^{commit}"
    if ($LASTEXITCODE -or $tagCommit -cne $commit) { throw 'Missing or moved release tag.' }
    git merge-base --is-ancestor $commit refs/remotes/origin/main
    if ($LASTEXITCODE) { throw 'The tagged commit must be part of main.' }
}
if ($Mode -eq 'check') { return }

$runId = $env:GITHUB_RUN_ID
$id = $env:CANDIDATE_ID
if ($runId -cnotmatch '^[1-9][0-9]*\z' -or $id -cnotmatch '^[1-9][0-9]*\z') {
    throw 'Missing release run or candidate artifact ID.'
}
if ($Mode -ne 'preview') {
    $name = if ($Mode -eq 'nuget') { 'nuget' } else { 'github-release' }
    $visibility = (Read-GitHub "repos/$repo").visibility
    $environment = Read-GitHub "repos/$repo/environments/$name"
    $reviews = Read-GitHub "repos/$repo/actions/runs/$runId/approvals"
    Assert-Publication $visibility $name $environment $reviews
}

$asset = Read-GitHub "repos/$repo/actions/artifacts/$id"
Assert-ReleaseArtifact $asset $id $runId $commit

# Preserve the original ZIP bytes for GitHub's SHA-256 check before extraction.
$work = New-Item -ItemType Directory -Path 'artifacts/release'
$archive = Join-Path $work.FullName 'artifact.zip'
$feed = Join-Path $work.FullName 'packages'
gh api "repos/$repo/actions/artifacts/$($asset.id)/zip" > $archive
if ($LASTEXITCODE -or "sha256:$((Get-FileHash -LiteralPath $archive).Hash)" -ne $asset.digest) {
    throw 'Invalid artifact digest.'
}
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $feed)
$manifest = & "$PSScriptRoot/Read-Distribution.ps1" -Candidates $feed
$notes = Get-ReleaseNotes $manifest $commit $tag (Get-Content -Raw -LiteralPath "$PSScriptRoot/../CHANGELOG.md")
$notes | Set-Content -LiteralPath (Join-Path $work.FullName 'notes.md') -Encoding utf8NoBOM
@(
    "## InfraSpecKit $tag ($Mode)"
    "Release run $runId / commit $commit / artifact $id"
    "Archive $($asset.digest)"
    ''
    '~~~'
    Get-Content -LiteralPath "$feed/SHA256SUMS"
    '~~~'
    ''
    $notes
) | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY
