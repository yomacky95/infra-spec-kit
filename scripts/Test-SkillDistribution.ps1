# Run only in a fresh sandbox created by the distribution checks.
param(
    [Parameter(Mandatory)][string]$Name,
    [Parameter(Mandatory)][string]$Program,
    [Parameter(Mandatory)][string]$Demo,
    [string[]]$Prefix = @(),
    [string]$ExpectedVersion
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
foreach ($agent in 'codex','claude','copilot') {
    $folder = @{ codex = '.agents'; claude = '.claude'; copilot = '.github' }[$agent]
    $skill = "$Demo/$folder/skills/use-infraspeckit"
    if (Test-Path -LiteralPath $skill) { throw "Use a fresh project for $agent." }
    $null = & $Program @Prefix skill install --agent $agent --output $Demo
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath "$skill/SKILL.md" -PathType Leaf) -or
        !(Test-Path -LiteralPath "$skill/references/azure.md" -PathType Leaf) -or
        (Test-Path -LiteralPath "$skill/agents/openai.yaml") -ne ($agent -eq 'codex')) {
        throw "$Name failed skill installation for $agent."
    }
    # Historical releases checked by Compare-Distribution have their own instructions.
    if ($ExpectedVersion) {
        $body = Get-Content -LiteralPath "$skill/SKILL.md" -Raw
        foreach ($fragment in "以下は公開版 $ExpectedVersion の例。",
            "[NuGet.org の infraspeckit $ExpectedVersion](https://www.nuget.org/packages/infraspeckit/$ExpectedVersion)",
            "dnx infraspeckit@$ExpectedVersion --source ", '1.3 系ではパスを使う。', '1.4 系以降では',
            '1.4.0 では編集案の JSON 出力は使えない。', 'catalog plan design.yaml --catalog catalogs --format json',
            '--before-snapshot before.snapshot.json --after-snapshot after.snapshot.json') {
            if (!$body.Contains($fragment)) { throw "$Name incorrect installed instructions for $agent." }
        }
    }
    $samples = "$skill/references/samples"
    $null = & $Program @Prefix test "$samples/storage.yaml" --snapshot "$samples/offline/storage.json"
    if ($LASTEXITCODE) { throw "$Name failed bundled sample for $agent." }

    Set-Content -LiteralPath "$skill/SKILL.md" -Value 'local edits' -NoNewline
    $null = & $Program @Prefix skill install --agent $agent --output $Demo 2>$null
    if ($LASTEXITCODE -ne 2 -or (Get-Content -LiteralPath "$skill/SKILL.md" -Raw) -cne 'local edits') {
        throw "$Name failed skill overwrite protection for $agent."
    }
}
Write-Host "$Name passed skill locations, bundled samples and overwrite protection."
