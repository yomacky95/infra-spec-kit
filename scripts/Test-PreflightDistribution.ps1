# Candidate-only contract. All CLI paths must also resolve inside the offline Linux container.
#requires -Version 7.4
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Program,
    [string[]]$Prefix = @()
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$schemas = Join-Path (Split-Path -Parent $PSScriptRoot) 'schemas'
$dir = "$Name-preflight"
$null = New-Item -ItemType Directory -Path $dir
(Get-Content storage.yaml -Raw).Replace('$.tags.Owner', '$..probeHidden') |
    Set-Content "$dir/invalid.yaml" -Encoding utf8NoBOM
(Get-Content storage.bindings.json -Raw).Replace('2025-08-01', '2025-08-02') |
    Set-Content "$dir/version.json" -Encoding utf8NoBOM

'{"resources":{"widget":{},"probeHidden":{"credentials":"probeHiddenValue"}}}' |
    Set-Content "$dir/unknown.json" -Encoding utf8NoBOM

function Test-PreflightCase {
    param([string[]]$Arguments, [string]$Scope, [string]$Status, [int]$Count, [string]$Code, $Path)
    $exit = @{ ready = 0; invalid = 1; incomplete = 1; error = 2 }[$Status]
    $label = "$Name preflight $Scope $Status $Code"
    foreach ($format in 'json','text') {
        $lines = & $Program @Prefix preflight @Arguments --format $format 2> "$dir/stderr"
        $actualExit = $LASTEXITCODE
        $output = $lines -join "`n"
        $markers = 'probeHidden|11111111-1111|/subscriptions/|rg-sample-prod|stsampleprod001|Example team|storage-main'
        if ($actualExit -ne $exit -or !$output -or $output -match $markers -or
            (Select-String -LiteralPath "$dir/stderr" -Pattern $markers -Quiet)) {
            throw "$label failed exit ($actualExit), output or non-disclosure check ($format)."
        }
        if ($format -eq 'text') {
            if (!$output.Contains("Preflight ($Scope): $Status") -or !$output.Contains('Test not run.') -or
                ($Scope -eq 'azure' -and !$output.Contains('Resource existence, permissions and GET response safety were not checked.'))) {
                throw "$label failed offline notice."
            }
            continue
        }
        if (!(Test-Json -Json $output -SchemaFile "$schemas/preflight.schema.json" -ErrorAction SilentlyContinue)) {
            throw "$label failed schema validation."
        }
        $result = $output | ConvertFrom-Json
        if ($result.scope -cne $Scope -or $result.status -cne $Status -or $result.testExecuted -or
            $result.assertionsChecked -ne $Count -or ($Code -and ($result.diagnostics.Count -ne 1 -or
            $result.diagnostics[0].code -cne $Code -or $result.diagnostics[0].path -cne $Path))) {
            throw "$label failed result check."
        }
    }
}

Test-PreflightCase @('storage.yaml') design ready 1
Test-PreflightCase @("$dir/invalid.yaml") design invalid 1 invalidOrUnsupportedPath '/resources/0/assertions/0/path'
Test-PreflightCase @('storage.yaml','--azure','storage.bindings.json') azure ready 1
Test-PreflightCase @('storage.yaml','--azure',"$dir/version.json") azure invalid 1 apiVersionMismatch '/resources/0'
Test-PreflightCase @('targets.yaml','--snapshot','targets-drift.json') snapshot incomplete 1 excluded '/resources/2'
Test-PreflightCase @('storage.yaml','--snapshot',"$dir/probeHidden.json") snapshot error 0 ISK001
Test-PreflightCase @('widgets.yaml','--snapshot',"$dir/unknown.json") snapshot invalid 0 unexpectedResource

foreach ($case in @(
    @{ Design = 'widgets'; Id = 'widget'; Key = 'capacity'; Value = 42; Assertions = 0 }
    @{ Design = 'storage'; Id = 'storage-main'; Key = 'supportsHttpsTrafficOnly'; Value = $false; Assertions = 1 }
)) {
    $design = $case.Design
    $snapshot = Get-Content "$design.json" -Raw | ConvertFrom-Json
    $snapshot.resources.($case.Id).properties.($case.Key) = $case.Value
    $snapshot | ConvertTo-Json -Depth 10 | Set-Content "$dir/$design.json" -Encoding utf8NoBOM
    $arguments = @("$design.yaml",'--snapshot',"$dir/$design.json")
    Test-PreflightCase $arguments snapshot ready $case.Assertions
    $lines = & $Program @Prefix test @arguments --format json
    $json = $lines -join "`n"
    if ($LASTEXITCODE -ne 1 -or !(Test-Json -Json $json -SchemaFile "$schemas/test-result.schema.json" -ErrorAction SilentlyContinue)) {
        throw "$Name failed $design drift exit or schema."
    }
    $result = $json | ConvertFrom-Json
    $failed = @($result.checks | Where-Object status -CEQ FAIL)
    if ($result.status -cne 'FAIL' -or $result.summary.fail -ne 1 -or $result.summary.error -or $result.summary.skip -or
        $failed.Count -ne 1 -or $failed[0].reason -cne 'valueMismatch' -or $failed[0].resourceId -cne $case.Id -or
        $failed[0].path -cne "/properties/$($case.Key)") { throw "$Name failed $design drift result." }
}
Write-Host "$Name passed offline preflight, non-disclosure and both ready-to-FAIL cases."
