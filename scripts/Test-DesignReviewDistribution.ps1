# Exercise the same fictional inputs in the installed Tool, dnx and the extracted binary.
param([string]$Name, [string]$Program, [string[]]$Prefix = @())
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$base = "$Name-design-review"

$null = & $Program @Prefix catalog scaffold widgets.yaml --output "$base-catalog"
if ($LASTEXITCODE) { throw "$Name failed to create a display catalog." }
$render = @('render', 'widgets-retry.yaml', '--baseline', 'widgets.yaml', '--catalog', "$base-catalog")
$null = & $Program @Prefix @render --output "$base.xlsx"
if ($LASTEXITCODE) { throw "$Name failed to create the change sheet." }
$cells = & "$PSScriptRoot/Read-WorkbookForDistribution.ps1" "$base.xlsx"
$cells | Set-Content "$base-cells.txt"
if ('設計差分' -notin $cells -or ($cells -join ' ') -notlike '*変更分 1件*新版全体 3件*') {
    throw "$Name counted the wrong catalog edits."
}
$null = & $Program @Prefix @render --format html --output "$base.html"
if ($LASTEXITCODE -or (Get-Content "$base.html" -Raw) -notlike '*変更分 1件*新版全体 3件*') {
    throw "$Name failed to match the HTML change list."
}
$null = & $Program @Prefix render targets.yaml --baseline change-history.yaml --format test-spec --output "$base-test.html"
if ($LASTEXITCODE -or (Get-Content "$base-test.html" -Raw) -notlike '*設計差分 8件*旧 /sku*旧版のみ*') {
    throw "$Name failed to identify a removed branch."
}
$null = & $Program @Prefix diff change-history.yaml targets.yaml --markdown "$base.md"
if ($LASTEXITCODE -or (Get-Content "$base.md" -Raw) -notlike '*| 合計 | 4 | 3 | 1 | 0 | 8 |*') {
    throw "$Name failed the counts-only review."
}
$null = & $Program @Prefix render keyed-arrays.yaml --baseline keyed-arrays-before.yaml --format html --output "$base-moved.html"
if ($LASTEXITCODE -or (Get-Content "$base-moved.html" -Raw) -notlike '*設計差分 1件*旧 /properties/routes/0/capacity*新 /properties/routes/1/capacity*') {
    throw "$Name lost a position after a move."
}
(Get-Content keyed-arrays.yaml -Raw).Replace('west, capacity: 20','north, capacity: 20') | Set-Content "$base.yaml"
$null = & $Program @Prefix render "$base.yaml" --baseline keyed-arrays.yaml --format html --output "$base-replaced.html"
if ($LASTEXITCODE) { throw "$Name failed to compare replaced keys." }
[xml]$doc = Get-Content "$base-replaced.html" -Raw
if ($doc.SelectNodes('//article').Count -ne 2 -or !$doc.SelectSingleNode('//article[@id="change1"]/a') -or
    $doc.SelectSingleNode('//article[@id="change2"]/a') -or $doc.InnerText -match 'north|west') {
    throw "$Name linked a removed item or exposed a key."
}
Write-Host "$Name verified design changes, catalog edits, links and Markdown."
