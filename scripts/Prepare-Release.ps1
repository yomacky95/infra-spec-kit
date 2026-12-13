#requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('preview','nuget','github')][string]$Mode)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Release.ps1"

function Read-GitHub([string]$Path) {
    $json = gh api $Path
    if ($LASTEXITCODE) { throw 'GitHub API request failed.' }
    return ($json | ConvertFrom-Json)
}

$repo = $env:GITHUB_REPOSITORY
$commit = $env:GITHUB_SHA
$runId = $env:CANDIDATE_RUN
$tag = $env:RELEASE_TAG
if ($repo -cne 'yomacky95/infra-spec-kit' -or $env:GITHUB_REF -cne 'refs/heads/main' -or
    $env:GITHUB_EVENT_NAME -cne 'workflow_dispatch' -or $commit -cnotmatch '^[0-9a-f]{40}$' -or
    $tag -cnotmatch '^v[0-9]+\.[0-9]+\.[0-9]+\z' -or $runId -cnotmatch '^[1-9][0-9]*\z') {
    throw 'Select main, a numeric CI run ID and a stable tag such as v0.1.0.'
}
if ($Mode -ne 'preview') {
    $tagCommit = git rev-parse --verify "refs/tags/$tag^{commit}"
    if ($LASTEXITCODE) { throw 'Create and verify the release tag before publishing.' }
    $visibility = (Read-GitHub "repos/$repo").visibility
    Assert-Publication $visibility $env:APPROVED_RUN_ID $runId $tagCommit $commit
}

$path = "repos/$repo/actions/runs/$runId"
$run = Read-GitHub $path
$list = Read-GitHub "$path/artifacts"
if ($list.total_count -ne 1) { throw 'Expected one CI artifact.' }
$asset = $list.artifacts[0]
Assert-ReleaseSource $run $asset $repo $commit $runId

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
    "CI run $runId / commit $commit / artifact $($asset.id)"
    ''
    '~~~'
    Get-Content -LiteralPath "$feed/SHA256SUMS"
    '~~~'
    ''
    $notes
) | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY
