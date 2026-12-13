# Shared by the read-only preview, publishing jobs and offline tests. No network or publishing.
function Get-ReleaseVersion {
    return ([xml](Get-Content -Raw "$PSScriptRoot/../Directory.Build.props")).Project.PropertyGroup.Version
}

function Assert-ReleaseSource {
    param([string]$Repository, [string]$Event, [string]$Ref, [string]$Commit, [string]$Tag, [string]$Mode)
    if ($Repository -cne 'yomacky95/infra-spec-kit' -or $Commit -cnotmatch '^[0-9a-f]{40}\z' -or
        $Tag -cnotmatch '^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z') {
        throw 'Invalid release repository, commit or stable version.'
    }
    if ($Event -ceq 'workflow_dispatch' -and $Ref -ceq 'refs/heads/main' -and $Mode -cin 'check','preview') {
        return
    }
    if ($Event -cne 'push' -or $Ref -cne "refs/tags/$Tag") {
        throw 'Use a new tag matching the project version. Manual runs only preview main.'
    }
}

function Assert-ReleaseArtifact {
    param($Artifact, [string]$Id, [string]$RunId, [string]$Commit)
    if ($Id -cnotmatch '^[1-9][0-9]*\z' -or "$($Artifact.id)" -cne $Id -or
        $RunId -cnotmatch '^[1-9][0-9]*\z' -or "$($Artifact.workflow_run.id)" -cne $RunId -or
        $Artifact.workflow_run.head_sha -cne $Commit -or $Artifact.name -cne 'infraspeckit-candidates' -or
        $Artifact.expired -ne $false -or $Artifact.digest -cnotmatch '^sha256:[0-9a-f]{64}\z') {
        throw 'Expected the original unexpired artifact from this release run and commit.'
    }
}

function Assert-Publication {
    param([string]$Visibility, [string]$EnvironmentName, $Environment, $Reviews)
    $required = @($Environment.protection_rules | Where-Object { $_.type -ceq 'required_reviewers' -and $_.reviewers.Count -gt 0 })
    $approved = @($Reviews | Where-Object { $_.state -ceq 'approved' } |
        ForEach-Object { $_.environments } | Where-Object { $_.name -ceq $EnvironmentName -and $_.id -eq $Environment.id })
    if ($Visibility -cne 'public' -or $Environment.name -cne $EnvironmentName -or !$Environment.id -or
        !$required.Count -or !$approved.Count) {
        throw 'Publication requires a public repository and explicit approval for this environment and run.'
    }
}

function Get-ReleaseNotes {
    param($Manifest, [string]$Commit, [string]$Tag, [string]$Changelog)
    $version = Get-ReleaseVersion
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
