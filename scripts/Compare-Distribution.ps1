#requires -Version 7.4
# Owner-side check. Use locally installed, verified executables and the published Git tag.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Published,
    [Parameter(Mandatory)][string]$Candidate
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path -Parent $PSScriptRoot
$old = (Resolve-Path -LiteralPath $Published).Path
$new = (Resolve-Path -LiteralPath $Candidate).Path
$publishedVersion = '0.2.0'
$tag = "v$publishedVersion"
$revision = git -C $root rev-parse --verify "$tag^{commit}"
if ($LASTEXITCODE) { throw "Missing $tag." }
$current = ([xml](Get-Content -Raw "$root/Directory.Build.props")).Project.PropertyGroup.Version
foreach ($pair in @(@($old, $publishedVersion), @($new, $current))) {
    $exe = $pair[0]
    $identity = & $exe --version
    if ($LASTEXITCODE -or ($identity -split '\+')[0] -cne $pair[1]) { throw "Expected version $($pair[1])." }
    if ($exe -eq $old -and $identity -cne "$publishedVersion+$revision") { throw "Published CLI differs from $tag." }
    Write-Host "Checking $identity"
}

function Assert-Output([string]$SchemaName, [string]$Left, [string]$Right) {
    if (!$Left -or $Left -cne $Right) { throw "Different $SchemaName JSON." }
    foreach ($dir in "$work/old","$root/schemas") {
        $options = @{ SchemaFile = "$dir/$SchemaName.schema.json" }
        # The evidence schema references test-result.schema.json in the same directory.
        if ($SchemaName -eq 'evidence' -and (Get-Command Test-Json).Parameters.ContainsKey('FetchExternalReference')) {
            $options.FetchExternalReference = $true
        }
        if (!(Test-Json -Json $Left @options)) { throw "Invalid $SchemaName JSON." }
    }
}

$work = [IO.Directory]::CreateTempSubdirectory('isk-compat-').FullName
Push-Location $work
try {
    $null = New-Item -ItemType Directory -Path "$work/old"
    foreach ($name in 'diagnostics','test-result','evidence') {
        $schema = git -C $root show "${tag}:schemas/$name.schema.json"
        if ($LASTEXITCODE) { throw "Missing schemas from $tag." }
        Set-Content -LiteralPath "$work/old/$name.schema.json" -Value $schema -Encoding utf8NoBOM
    }
    foreach ($file in 'storage.yaml','widgets.yaml','targets.yaml','change-history.yaml','invalid.yaml',
        'catalogs/storage.catalog.yaml','offline/storage.json','offline/widgets.json','offline/targets-drift.json',
        'catalogs/widgets.catalog.yaml','widgets-strict.yaml','invalid-policy.yaml','keyed-arrays.yaml','offline/keyed-arrays.json') {
        $sample = git -C $root show "${tag}:samples/$file"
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
    foreach ($case in $cases) {
        $arguments = $case.Args + @('--format','json')
        $review = $arguments -contains '--baseline'
        Write-Host "Comparing $($case.Args -join ' ')"
        $outputs = foreach ($side in 'old','new') {
            $exe = if ($side -eq 'old') { $old } else { $new }
            $extra = @()
            if ($review) { $extra = @('--evidence',"$side.json") }
            $lines = & $exe @arguments @extra
            if ($LASTEXITCODE -ne $case.Exit) { throw "Unexpected exit $LASTEXITCODE on $side." }
            $lines -join [Environment]::NewLine
        }
        $schema = if ($arguments[0] -eq 'test') { 'test-result' } else { 'diagnostics' }
        Assert-Output $schema $outputs[0] $outputs[1]
        if ($review) {
            Assert-Output evidence (Get-Content old.json -Raw) (Get-Content new.json -Raw)
        }
    }
    Write-Host "Matched $($cases.Count) CLI cases and evidence against both schema sets."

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
