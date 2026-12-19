param(
    [Parameter(Mandatory)][string]$Base,
    [Parameter(Mandatory)][hashtable]$Labels
)
$ErrorActionPreference = 'Stop'
$excel = (& "$PSScriptRoot/Read-WorkbookForDistribution.ps1" "$Base.xlsx") -join "`n"
$html = Get-Content "$Base.html" -Raw
foreach ($label in $Labels.Keys) {
    $value = [regex]::Escape($Labels[$label])
    $key = [regex]::Escape($label)
    if ($excel -cnotmatch "=$key\t[A-Z]+\d+=$value(?:\s|$)" -or
        $html -cnotmatch "$key\s*<code>[^<]+</code></th><td>\s*<strong>$value</strong>") {
        throw "Failed report label check for $Base ($label)."
    }
}
