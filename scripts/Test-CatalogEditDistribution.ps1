# Candidate only. Use the samples installed by Test-SkillDistribution, including in the offline container.
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Program,
    [Parameter(Mandatory)][string]$Demo,
    [string[]]$Prefix = @()
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$samples = "$Demo/.agents/skills/use-infraspeckit/references/samples"
$design = "$samples/widgets-retry.yaml"
$snapshot = "$samples/offline/widgets-retry.json"
$before = "$samples/catalogs/widgets.catalog.yaml"
$after = "$samples/reviewed-catalogs/widgets.catalog.yaml"
$inputs = $design, $snapshot, $before, $after
$initial = (Get-FileHash -LiteralPath $inputs).Hash

function Invoke-CatalogExample([int]$Expected, [string[]]$Arguments) {
    $lines = & $Program @Prefix @Arguments
    if ($LASTEXITCODE -ne $Expected) { throw "$Name $($Arguments -join ' ') returned $LASTEXITCODE, expected $Expected." }
    $lines -join "`n"
}

function Assert-StrictGaps([string[]]$InputArgs, [string[]]$Paths) {
    $result = Invoke-CatalogExample 1 (@('validate') + $InputArgs + @('--strict','--format','json')) | ConvertFrom-Json
    if ($result.catalogMode -cne 'strict' -or $result.diagnostics.Count -ne $Paths.Count -or
        ($result.diagnostics | Where-Object code -CNE 'ISK406') -or
        ($result.catalogs[0].unregisteredPaths -join ',') -cne ($Paths -join ',')) {
        throw "$Name unexpected API gaps for $($InputArgs[0])."
    }
}

Assert-StrictGaps @("$samples/storage.yaml",'--catalog',"$samples/catalogs/storage.catalog.yaml") @(
    '/location','/kind','/sku/name','/properties/minimumTlsVersion'
)
$missing = '/properties/featureEnabled','/properties/retryCount'
foreach ($step in 'before','after') {
    $catalog = if ($step -eq 'before') { $before } else { $after }
    $exit = if ($step -eq 'before') { 1 } else { 0 }
    $inputArgs = @($design,'--catalog',$catalog)
    $plan = Invoke-CatalogExample $exit (@('catalog','plan') + $inputArgs)
    $coverage = Invoke-CatalogExample $exit (@('catalog','coverage') + $inputArgs + @('--format','json')) | ConvertFrom-Json
    $group = $coverage.groups[0]
    if ($coverage.groups.Count -ne 1 -or $group.totalPaths -ne 3 -or $group.status -cne 'matched') {
        throw "$Name unexpected coverage for $step."
    }
    if ($step -eq 'before') {
        if (($group.missingPaths -join ',') -cne ($missing -join ',') -or
            ($plan -split "`n" | Select-Object -Skip 1) -join ',' -cne "  ADD     $($missing[0]),  ADD     $($missing[1])") {
            throw "$Name unexpected initial edits."
        }
    } elseif ($group.missingPaths.Count -or !$plan.EndsWith('No edits needed.')) {
        throw "$Name still needs edits."
    }
    Assert-StrictGaps $inputArgs $missing
    $json = Invoke-CatalogExample 0 (@('test') + $inputArgs + @('--snapshot',$snapshot,'--format','json',
        '--report',"$Demo/$step.html",'--evidence',"$Demo/$step.json"))
    if (($json | ConvertFrom-Json).summary.pass -ne 3) { throw "$Name expected three passing checks." }
    if ($step -eq 'before') { $baseline = $json }
    elseif ($json -cne $baseline -or (Get-FileHash "$Demo/before.json").Hash -cne (Get-FileHash "$Demo/after.json").Hash) {
        throw "$Name editing labels changed the verdict or evidence."
    }
}

$base = "$Demo/retry"
foreach ($format in 'xlsx','html') {
    $null = Invoke-CatalogExample 0 @('render',$design,'--catalog',$after,'--format',$format,'--output',"$base.$format")
}
& "$PSScriptRoot/Test-LabelsDistribution.ps1" -Base $base -Labels @{ '容量' = '0'; '機能の有効化' = 'false'; '再試行回数' = '3' }
$report = Get-Content "$Demo/after.html" -Raw
foreach ($item in @{ capacity = '容量'; featureEnabled = '機能の有効化'; retryCount = '再試行回数' }.GetEnumerator()) {
    if (!$report.Contains("<strong>$($item.Value)</strong><code>/properties/$($item.Key)</code>")) {
        throw "$Name missing report label for $($item.Key)."
    }
}
if (((Get-FileHash -LiteralPath $inputs).Hash -join ',') -cne ($initial -join ',')) { throw "$Name modified an input." }
Write-Host "$Name verified bundled catalog edits, strict API gaps, three report labels and unchanged evidence."
