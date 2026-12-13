#requires -Version 7.0
# Owner-side read-only audit. Keep repository credentials out of build workflows.
[CmdletBinding()]
param(
    [string]$Gitleaks = 'gitleaks',
    [string]$Candidates,
    [switch]$IncludeGitHub
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$flags = @('--no-banner', '--redact', '--log-level', 'error')
$failures = [Collections.Generic.List[string]]::new()

function Test-PrivateText([string]$Name, [string[]]$Content) {
    if (!$Content) { return }
    $Content | & $Gitleaks stdin @flags
    if ($LASTEXITCODE) { $failures.Add("$Name (scan code $LASTEXITCODE)") }
}

$root = Split-Path -Parent $PSScriptRoot
$shallow = git -C $root rev-parse --is-shallow-repository
if ($LASTEXITCODE -or $shallow -ne 'false') { throw 'A complete Git checkout is required for the history audit.' }
$count = git -C $root rev-list --count --all
if ($LASTEXITCODE -or !$count -or $count -eq '0') { throw 'No Git history to inspect.' }
& $Gitleaks git '--log-opts=--all --diff-merges=first-parent' @flags $root
if ($LASTEXITCODE) { $failures.Add("Git history (scan code $LASTEXITCODE)") }
$messages = git -C $root log --all --format='%B'
if ($LASTEXITCODE) { throw 'Could not inspect commit messages.' }
Test-PrivateText 'Commit messages' $messages
$paths = git -C $root log --all --name-only --format= --diff-merges=first-parent
if ($LASTEXITCODE) { throw 'Could not inspect historical file names.' }
if ($paths | Where-Object { $_ -match '(^|/)(\.azure|\.aws|reports|snapshots|artifacts)/|(^|/)(\.env(\..*)?|secrets\.json)$|\.local\.(json|ya?ml|html)$|\.(pfx|p12|pem|key|publishsettings|tfstate|xlsx|nupkg)$' }) {
    $failures.Add('Review historical paths for local data, private keys or generated outputs.')
}
$emails = git -C $root log --all --format='%ae%n%ce'
if ($LASTEXITCODE) { throw 'Could not inspect Git identities.' }
if ($emails | Where-Object { $_ -ne 'noreply@github.com' -and $_ -notmatch '^[^@\s]+@users\.noreply\.github\.com$' }) {
    $failures.Add('Review Git author/committer addresses outside GitHub noreply.')
}
Write-Host "Inspected $count reachable commits including merge changes, messages, paths and identities."
if ($Candidates) {
    if (!(Test-Path -LiteralPath $Candidates -PathType Container)) { throw 'Missing candidate directory.' }
    & $Gitleaks dir --max-archive-depth 3 @flags $Candidates
    if ($LASTEXITCODE) { $failures.Add("Candidate directory (scan code $LASTEXITCODE)") }
}

if ($IncludeGitHub) {
    Push-Location $root
    try { $repo = gh repo view --json nameWithOwner --jq .nameWithOwner }
    finally { Pop-Location }
    if ($LASTEXITCODE -or !$repo) { throw 'Cannot determine GitHub repository.' }
    foreach ($endpoint in 'issues?state=all', 'issues/comments', 'pulls/comments', 'comments') {
        $content = gh api --paginate "repos/$repo/$endpoint" --jq '.[] | [.title, .body] | .[] | select(. != null)'
        if ($LASTEXITCODE) { throw "Could not read $endpoint." }
        Test-PrivateText $endpoint $content
    }
    $pulls = @(gh api --paginate "repos/$repo/pulls?state=all" --jq '.[].number')
    if ($LASTEXITCODE) { throw 'Could not list pull requests.' }
    foreach ($number in $pulls) {
        $reviews = gh api --paginate "repos/$repo/pulls/$number/reviews" --jq '.[].body'
        if ($LASTEXITCODE) { throw "Could not read PR $number reviews." }
        Test-PrivateText "PR $number reviews" $reviews
    }
    $runs = @(gh api --paginate "repos/$repo/actions/runs?status=completed" --jq '.workflow_runs[].id')
    if ($LASTEXITCODE) { throw 'Could not list completed runs.' }
    foreach ($id in $runs) {
        $log = gh run view $id --repo $repo --log 2>$null
        if ($LASTEXITCODE -or !$log) { $failures.Add("Unavailable Actions log $id"); continue }
        Test-PrivateText "Actions $id" $log
    }
    Write-Host "Reviewed issue and PR text, $($pulls.Count) PR review threads and $($runs.Count) completed runs."
}
if ($failures.Count) { throw ($failures -join '; ') }
Write-Host 'No Gitleaks findings in the selected inputs. Manual disclosure review is still required.'
