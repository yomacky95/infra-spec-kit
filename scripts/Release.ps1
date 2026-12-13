# Shared by the read-only preview, publishing jobs and offline tests. No network or publishing.
function Assert-ReleaseSource {
    param($Run, $Artifact, [string]$Repository, [string]$Commit, [string]$RunId)
    if ($RunId -cnotmatch '^[1-9][0-9]*$' -or "$($Run.id)" -cne $RunId -or
        $Run.path -cne '.github/workflows/ci.yml' -or $Run.event -cne 'workflow_dispatch' -or
        $Run.head_repository.full_name -cne $Repository -or $Run.head_branch -cne 'main' -or
        $Run.head_sha -cne $Commit -or $Run.status -cne 'completed' -or
        $Run.conclusion -cne 'success' -or $Run.run_attempt -ne 1) {
        throw 'Use a fresh successful manual CI run on the selected main commit.'
    }
    if ($Artifact.name -cne 'infraspeckit-candidates' -or $Artifact.expired -ne $false -or
        "$($Artifact.id)" -cnotmatch '^[1-9][0-9]*$' -or
        $Artifact.digest -cnotmatch '^sha256:[0-9a-f]{64}$') {
        throw 'Missing, expired or unverifiable candidate artifact.'
    }
}

function Assert-Publication {
    param([string]$Visibility, [string]$Approval, [string]$RunId, [string]$TagCommit, [string]$Commit)
    if ($Visibility -cne 'public' -or $RunId -cnotmatch '^[1-9][0-9]*\z' -or $Approval -cne $RunId -or
        $Commit -cnotmatch '^[0-9a-f]{40}$' -or $TagCommit -cne $Commit) {
        throw 'Publication requires a public repository, an approved CI run and a matching tag.'
    }
}

function Get-ReleaseNotes {
    param($Manifest, [string]$Commit, [string]$Tag, [string]$Changelog)
    $version = ([xml](Get-Content -Raw -LiteralPath "$PSScriptRoot/../Directory.Build.props")).Project.PropertyGroup.Version
    if ($Tag -cne "v$version" -or $Manifest.version -cne $version -or $Manifest.commit -cne $Commit) {
        throw 'Mismatch between release tag, project version, manifest or commit.'
    }
    $sections = @($Changelog -split '(?m)^## ' | Where-Object {
        $_ -cmatch ('^' + [regex]::Escape($version) + '(?:（未リリース）)?\r?\n')
    })
    if ($sections.Count -ne 1) { throw 'Expected exactly one changelog section for this version.' }
    $body = ($sections[0] -split '\n', 2)[1].Trim()
    if (!$body) { throw 'Empty release notes.' }
    $base = "https://github.com/yomacky95/infra-spec-kit/blob/$Tag"
    return $body.Replace('](docs/', "]($base/docs/").Replace('](.agents/', "]($base/.agents/")
}
