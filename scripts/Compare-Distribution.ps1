#requires -Version 7.4
# Owner-side check. Use locally installed, verified executables and the published Git tag.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Published,
    [Parameter(Mandatory)][string]$Candidate,
    [ValidateSet('0.2.0','0.3.1')][string]$PublishedVersion = '0.2.0'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path -Parent $PSScriptRoot
$old = (Resolve-Path -LiteralPath $Published).Path
$new = (Resolve-Path -LiteralPath $Candidate).Path
$tag = "v$PublishedVersion"
$revision = git -C $root rev-parse --verify "refs/tags/$tag^{commit}"
if ($LASTEXITCODE) { throw "Missing $tag." }
$head = git -C $root rev-parse --verify HEAD
if ($LASTEXITCODE) { throw 'Missing candidate commit.' }
$current = ([xml](Get-Content -Raw "$root/Directory.Build.props")).Project.PropertyGroup.Version
foreach ($pair in @(@($old, "$PublishedVersion+$revision"), @($new, "$current+$head"))) {
    $exe = $pair[0]
    $identity = (& $exe --version) -join "`n"
    if ($LASTEXITCODE -or $identity -cne $pair[1]) { throw "Expected CLI identity $($pair[1])." }
    Write-Host "Checking $identity"
}

function Assert-Output([string]$SchemaName, [string]$Left, [string]$Right) {
    if (!$Left -or !$Right) { throw "Missing $SchemaName JSON." }
    foreach ($dir in "$work/old","$root/schemas") {
        $options = @{ SchemaFile = "$dir/$SchemaName.schema.json" }
        # The evidence schema references test-result.schema.json in the same directory.
        if ($SchemaName -eq 'evidence' -and (Get-Command Test-Json).Parameters.ContainsKey('FetchExternalReference')) {
            $options.FetchExternalReference = $true
        }
        foreach ($json in $Left,$Right) {
            if (!(Test-Json -Json $json @options)) { throw "Invalid $SchemaName JSON for $dir." }
        }
    }
    if ($Left -ceq $Right) { return }
    # Preserve the original 0.2.0 check. In 0.3.1 compare structured fields, not explanatory prose.
    if ($PublishedVersion -eq '0.3.1') {
        $before = [System.Text.Json.Nodes.JsonNode]::Parse($Left)
        $after = [System.Text.Json.Nodes.JsonNode]::Parse($Right)
        if ($SchemaName -eq 'diagnostics') {
            foreach ($doc in $before,$after) {
                foreach ($item in $doc['diagnostics']) {
                    $null = $item.Remove('message')
                    $null = $item.Remove('suggestion')
                }
            }
        }
        if ([System.Text.Json.Nodes.JsonNode]::DeepEquals($before, $after)) { return }
    }
    throw "Different $SchemaName JSON for $tag and HEAD. See the preceding command."
}

$work = [IO.Directory]::CreateTempSubdirectory('isk-compat-').FullName
Push-Location $work
try {
    $null = New-Item -ItemType Directory -Path "$work/old"
    $schemas = @('diagnostics','test-result','evidence')
    $samples = @('storage.yaml','widgets.yaml','targets.yaml','change-history.yaml','invalid.yaml',
        'catalogs/storage.catalog.yaml','offline/storage.json','offline/widgets.json','offline/targets-drift.json',
        'catalogs/widgets.catalog.yaml','widgets-strict.yaml','invalid-policy.yaml','keyed-arrays.yaml','offline/keyed-arrays.json')
    if ($PublishedVersion -eq '0.3.1') {
        $schemas += 'catalog-coverage'
        $samples += 'starter.yaml','display-catalogs/starter.catalog.yaml'
    }
    foreach ($name in $schemas) {
        $schema = git -C $root show "${revision}:schemas/$name.schema.json"
        if ($LASTEXITCODE) { throw "Missing schemas from $tag." }
        Set-Content -LiteralPath "$work/old/$name.schema.json" -Value $schema -Encoding utf8NoBOM
    }
    foreach ($file in $samples) {
        $sample = git -C $root show "${revision}:samples/$file"
        if ($LASTEXITCODE) { throw "Missing $file from $tag." }
        Set-Content -LiteralPath (Split-Path $file -Leaf) -Value $sample -Encoding utf8NoBOM
    }
    $cases = @(
        @{ Args = 'validate','storage.yaml'; Exit = 0 }
        @{ Args = 'validate','storage.yaml','--catalog','storage.catalog.yaml'; Exit = 0 }
        @{ Args = 'validate','storage.yaml','--catalog','storage.catalog.yaml','--strict'; Exit = 1 }
        @{ Args = 'validate','widgets-strict.yaml','--catalog','widgets.catalog.yaml','--strict'; Exit = 0 }
        @{ Args = 'validate','invalid-policy.yaml','--catalog','widgets.catalog.yaml'; Exit = 1 }
        @{ Args = 'validate','widgets.yaml'; Exit = 0 }
        @{ Args = 'validate','targets.yaml'; Exit = 0 }
        @{ Args = 'validate','invalid.yaml'; Exit = 1 }
        @{ Args = 'validate','missing.yaml'; Exit = 2 }
        @{ Args = 'test','storage.yaml','--snapshot','storage.json'; Exit = 0 }
        @{ Args = 'test','widgets.yaml','--snapshot','widgets.json'; Exit = 0 }
        @{ Args = 'test','keyed-arrays.yaml','--snapshot','keyed-arrays.json'; Exit = 0 }
        @{ Args = 'test','targets.yaml','--snapshot','targets-drift.json','--baseline','change-history.yaml'; Exit = 1 }
        @{ Args = 'test','widgets.yaml','--snapshot','invalid.yaml'; Exit = 2 }
    )
    if ($PublishedVersion -eq '0.3.1') {
        foreach ($side in 'old','new') {
            $exe = if ($side -eq 'old') { $old } else { $new }
            & "$PSScriptRoot/Test-SkillDistribution.ps1" -Name $side -Program $exe -Demo "$side-demo"
            $null = & $exe catalog scaffold starter.yaml --output "$side-draft"
            if ($LASTEXITCODE) { throw "Cannot scaffold starter on $side." }
            foreach ($format in 'xlsx','html') {
                $null = & $exe render starter.yaml --catalog starter.catalog.yaml --format $format --output "$side-starter.$format"
                if ($LASTEXITCODE) { throw "Cannot render starter $format on $side." }
            }
            & "$PSScriptRoot/Test-LabelsDistribution.ps1" -Base "$side-starter" -Labels @{
                '同時に受け付ける注文数' = '10'; '外部からのアクセス' = '許可しない'
            }
        }
        $cases += @(
            @{ Args = 'catalog','coverage','starter.yaml','--catalog'; Draft = $true; Exit = 1 }
            @{ Args = 'catalog','coverage','starter.yaml','--catalog','starter.catalog.yaml'; Exit = 0 }
            @{ Args = 'validate','starter.yaml','--catalog','starter.catalog.yaml'; Exit = 0 }
        )
    }
    foreach ($case in $cases) {
        $review = $case.Args -contains '--baseline'
        Write-Host "Comparing $($case.Args -join ' ') $($case.Draft ? '<draft>' : '')"
        $outputs = foreach ($side in 'old','new') {
            $exe = if ($side -eq 'old') { $old } else { $new }
            $arguments = $case.Args
            if ($case.Draft) { $arguments += "$side-draft" }
            if ($review) { $arguments += '--evidence',"$side.json" }
            $lines = & $exe @arguments --format json
            if ($LASTEXITCODE -ne $case.Exit) { throw "Unexpected exit $LASTEXITCODE on $side." }
            $lines -join [Environment]::NewLine
        }
        $schema = switch ($case.Args[0]) {
            'test' { 'test-result' }
            'catalog' { 'catalog-coverage' }
            default { 'diagnostics' }
        }
        Assert-Output $schema $outputs[0] $outputs[1]
        $paths = '/properties/capacity,/properties/publicAccess'
        if ($schema -eq 'catalog-coverage') {
            $result = $outputs[0] | ConvertFrom-Json
            $status = if ($case.Draft) { 'incomplete' } else { 'complete' }
            $missing = if ($case.Draft) { $paths } else { '' }
            if ($result.status -cne $status -or $result.groups.Count -ne 1 -or $result.groups[0].totalPaths -ne 2 -or
                ($result.groups[0].missingPaths -join ',') -cne $missing) { throw "Unexpected $status coverage." }
        } elseif ($case.Args[1] -eq 'starter.yaml') {
            $catalogs = ($outputs[0] | ConvertFrom-Json).catalogs
            if ($catalogs.Count -ne 1 -or $catalogs[0].status -cne 'matched' -or
                ($catalogs[0].unregisteredPaths -join ',') -cne $paths) { throw 'Display catalog changed API coverage.' }
        }
        if ($review) {
            Assert-Output evidence (Get-Content old.json -Raw) (Get-Content new.json -Raw)
        }
    }
    Write-Host "Matched $($cases.Count) CLI cases and evidence against both schema sets."

    # Full report comparisons belong to the original 0.2.0 baseline only.
    if ($PublishedVersion -eq '0.3.1') { return }
    foreach ($design in 'storage','keyed-arrays') {
        $catalog = @()
        if ($design -eq 'storage') { $catalog = @('--catalog','storage.catalog.yaml') }
        foreach ($format in 'xlsx','html','test-spec') {
            $reports = foreach ($side in 'old','new') {
                $exe = if ($side -eq 'old') { $old } else { $new }
                $file = if ($format -eq 'xlsx') { "$side.xlsx" } else { "$side-$format.html" }
                $file = "$design-$file"
                $null = & $exe render "$design.yaml" @catalog --format $format --output $file
                if ($LASTEXITCODE) { throw "Cannot render $file." }
                if ($format -eq 'xlsx') {
                    & "$PSScriptRoot/Read-WorkbookForDistribution.ps1" $file | ConvertTo-Json -AsArray -Compress
                } else {
                    Get-Content -LiteralPath $file -Raw
                }
            }
            if (!$reports[0] -or $reports[0] -cne $reports[1]) { throw "Changed $design $format report." }
            if ($design -eq 'keyed-arrays' -and $reports[1] -cmatch 'east|west') { throw "Unmasked key in $format." }
            Write-Host "Matched $design $format report."
        }
    }
} finally {
    Pop-Location
    if ([IO.Path]::GetDirectoryName($work) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
        [IO.Path]::GetFileName($work).StartsWith('isk-compat-')) {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
