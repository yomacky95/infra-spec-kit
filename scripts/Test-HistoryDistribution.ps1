# Run inside the temporary distribution workspace. All files use fictional sample data.
param([string]$Name, [string]$Program, [string[]]$Prefix = @())
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$base = "$Name-history"
$yaml = Get-Content keyed-arrays.yaml -Raw
$yaml.Replace('east, capacity: 10', 'swap').Replace('west, capacity: 20', 'east, capacity: 10').Replace(
    'swap', 'west, capacity: 20') | Set-Content "$base.yaml" -Encoding utf8NoBOM
$inputJson = Get-Content keyed-arrays.json -Raw
$inputJson.Replace('"capacity": 10', '"capacity": 11') | Set-Content "$base-1.json"
$inputJson.Replace('"capacity": 20', '"capacity": 21') | Set-Content "$base-3.json"
'{"resources":{},"skipped":["delivery"]}' | Set-Content "$base-4.json"
$runs = @(
    @{design='keyed-arrays.yaml'; snapshot="$base-1.json"; evidence="$base-a.json"}
    @{design="$base.yaml"; snapshot='keyed-arrays.json'; evidence="$base-b.json"}
    @{design="$base.yaml"; snapshot="$base-3.json"; evidence="$base-c.json"}
    @{design="$base.yaml"; snapshot="$base-4.json"; evidence="$base-d.json"}
)
@{runs=$runs} | ConvertTo-Json -Depth 4 | Set-Content "$base-list.json"
for ($i = 0; $i -lt $runs.Count; $i++) {
    $run = $runs[$i]
    $null = & $Program @Prefix test $run.design --snapshot $run.snapshot --evidence $run.evidence
    if ($LASTEXITCODE -ne @(1,0,1,1)[$i]) { throw "$Name failed history run $i." }
}

$review = @('compare-history', "$base-list.json", '--match-array-keys', '--format', 'json')
$json = & $Program @Prefix @review --report "$base.html" --markdown "$base.md"
if ($LASTEXITCODE -ne 1) { throw "$Name failed history." }
$data = $json | ConvertFrom-Json
$json | Set-Content "$base.json"
if (($data.runs.status -join ',') -cne 'FAIL,PASS,FAIL,SKIP' -or $data.intervals.Count -ne 3 -or
    $data.intervals[0].summary.resolved -ne 1 -or $data.intervals[1].summary.newFailures -ne 1 -or
    $data.intervals[2].summary.incomparable -ne 7) { throw "$Name wrong intervals." }
$md = Get-Content "$base.md" -Raw
$html = Get-Content "$base.html" -Raw
if (($json + $html + $md) -cmatch 'east|west' -or $md -cmatch 'delivery|capacity|routes|\.json|\.yaml') {
    throw "$Name disclosed a sample identifier."
}
for ($i = 0; $i -lt 3; $i++) {
    $a = $runs[$i]
    $b = $runs[$i + 1]
    $pair = @('compare-results', $a.evidence, $b.evidence, '--previous-design', $a.design, '--design', $b.design,
        '--before-snapshot', $a.snapshot, '--after-snapshot', $b.snapshot, '--format', 'json', '--match-array-keys')
    $single = & $Program @Prefix @pair
    if ($LASTEXITCODE -ne 1 -or ($single | ConvertFrom-Json | ConvertTo-Json -Depth 10 -Compress) -cne
        ($data.intervals[$i] | ConvertTo-Json -Depth 10 -Compress)) { throw "$Name interval $i disagrees with compare-results." }
    $count = "比較不能 $($data.intervals[$i].summary.incomparable)行・論理 ID 1件"
    if (!$html.Contains($count) -or !$md.Contains($count)) { throw "$Name inconsistent counts." }
}
$inputJson | Set-Content "$base-3.json"
$rejected = & $Program @Prefix @review --report "$base-invalid.html" --markdown "$base-invalid.md" 2>$null
if ($LASTEXITCODE -ne 2 -or $rejected -or (Test-Path "$base-invalid.html") -or (Test-Path "$base-invalid.md")) {
    throw "$Name accepted a mismatched intermediate snapshot."
}
Write-Host "$Name verified keyed replay, adjacent pairs, history HTML and Markdown."
