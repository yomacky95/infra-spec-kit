#requires -Version 7.4
# Both commands compare change-history.yaml to targets.yaml. Only test evaluates targets-drift.json.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Diff,
    [Parameter(Mandatory)][string]$Review
)
$ErrorActionPreference = 'Stop'
$designOnly = [System.Text.Json.Nodes.JsonNode]::Parse((Get-Content -LiteralPath $Diff -Raw))
$snapshot = [System.Text.Json.Nodes.JsonNode]::Parse((Get-Content -LiteralPath $Review -Raw))
if ([string]$designOnly['source'] -cne 'design' -or !$designOnly.ContainsKey('result') -or
    $null -ne $designOnly['result'] -or $designOnly['design']['changes'].Count -ne 8) {
    throw 'Expected eight design changes and a null result from diff.'
}
if ([string]$snapshot['source'] -cne 'snapshot' -or [string]$snapshot['result']['status'] -cne 'FAIL' -or
    ![System.Text.Json.Nodes.JsonNode]::DeepEquals($designOnly['design'], $snapshot['design'])) {
    throw 'Expected the same design changes alongside a failed snapshot test.'
}
