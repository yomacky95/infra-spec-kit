#requires -Version 7.4
[CmdletBinding()]
param(
    [string]$Candidates = 'artifacts/candidates',
    [ValidateSet('Tool','Native','Container')][string]$Mode = 'Tool',
    [string]$Rid,
    [switch]$CompareTool
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false # Exit codes 1 and 2 are test cases.
$root = Split-Path -Parent $PSScriptRoot
$feed = (Resolve-Path -LiteralPath $Candidates).Path
$manifest = & "$PSScriptRoot/Read-Distribution.ps1" -Candidates $feed
$version = $manifest.version
if ($Mode -eq 'Tool' -and $CompareTool) { throw 'Use -CompareTool with Native or Container.' }

function Test-Contract([string]$Name, [string]$Program, [string[]]$Prefix) {
    $identity = (& $Program @Prefix --version) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $identity -cne "$version+$($manifest.commit)") {
        throw "$Name failed version check for $version."
    }
    $demo = "$Name-demo"
    $null = New-Item -ItemType Directory -Path "$work/$demo"
    $null = & $Program @Prefix init --output $demo
    if ($LASTEXITCODE -ne 0) { throw "$Name failed to initialize an offline demo." }
    $initial = (Get-FileHash -LiteralPath "$work/$demo/design.yaml","$work/$demo/snapshot.json").Hash
    $null = & $Program @Prefix init --output $demo 2>$null
    $code = $LASTEXITCODE
    $again = (Get-FileHash -LiteralPath "$work/$demo/design.yaml","$work/$demo/snapshot.json").Hash
    if ($code -ne 2 -or $initial[0] -cne $again[0] -or $initial[1] -cne $again[1]) { throw "$Name failed init overwrite protection." }
    & "$PSScriptRoot/Test-SkillDistribution.ps1" -Name $Name -Program $Program -Prefix $Prefix -Demo $demo -ExpectedVersion $version
    & "$PSScriptRoot/Test-PreflightDistribution.ps1" -Name $Name -Program $Program -Prefix $Prefix
    Test-CatalogReports $Name $Program $Prefix $demo
    & "$PSScriptRoot/Test-CatalogEditDistribution.ps1" -Name $Name -Program $Program -Prefix $Prefix -Demo $demo
    Test-OfflineDemo $Name $Program $Prefix $demo
    & "$PSScriptRoot/Test-HistoryDistribution.ps1" -Name $Name -Program $Program -Prefix $Prefix
    & "$PSScriptRoot/Test-DesignReviewDistribution.ps1" -Name $Name -Program $Program -Prefix $Prefix
}

function Test-CatalogPlan([string]$Name, [string]$Program, [string[]]$Prefix, [string]$demo) {
    # Extend the protected design without regenerating its draft. This exercises all three actions.
    $design = "$demo/extended.yaml"
    (Get-Content "$demo/protected.yaml" -Raw).TrimEnd() + "`n        retries: probeSetting" |
        Set-Content $design -Encoding utf8NoBOM
    $stderr = "$demo/plan.stderr"
    $lines = & $Program @Prefix catalog plan $design --catalog "$demo/protected" --catalog-version draft 2> $stderr
    if ($LASTEXITCODE -ne 1 -or (Get-Item $stderr).Length -or
        ($lines -join "`n") -cne (@(
            'example | Example.Provider/widgets | API 2099-01-01 | catalog draft'
            '  UPDATE  /properties/capacity'
            '  REVIEW  /properties/credentials'
            '  UPDATE  /properties/publicAccess'
            '  ADD     /properties/retries'
        ) -join "`n")) { throw "$Name failed read-only catalog plan or non-disclosure check." }

    $lines = & $Program @Prefix catalog plan storage.yaml --catalog storage.catalog.yaml 2> $stderr
    if ($LASTEXITCODE -or (Get-Item $stderr).Length -or $lines.Count -ne 2 -or $lines[1] -cne '  No edits needed.') {
        throw "$Name failed complete catalog plan."
    }
    $lines = & $Program @Prefix catalog plan $design --catalog "$demo/protected" --catalog-version probeAbsent 2> $stderr
    if ($LASTEXITCODE -ne 2 -or $lines -or (Get-Content $stderr -Raw).Trim() -cne
        'Cannot plan display edits (ISK305). Check inputs with validate.') {
        throw "$Name failed catalog plan error handling."
    }
    $samples = "$demo/.agents/skills/use-infraspeckit/references/samples"
    $schema = "$root/schemas/catalog-plan.schema.json"
    $cases = @(
        @{ Input = 'storage.yaml'; Catalog = 'storage.catalog.yaml'; Exit = 0; Edits = '' }
        @{ Input = $design; Catalog = "$demo/protected"; Version = 'draft'; Exit = 1
           Edits = 'update /properties/capacity,review /properties/credentials,update /properties/publicAccess,add /properties/retries' }
        @{ Input = $design; Catalog = "$demo/protected"; Version = 'probeAbsent'; Exit = 2; Edits = '' }
        @{ Input = "$samples/widgets-retry.yaml"; Catalog = "$samples/reviewed-catalogs/widgets.catalog.yaml"; Exit = 0; Edits = '' }
    )
    $results = foreach ($case in $cases) {
        $options = @($case.Input, '--catalog', $case.Catalog, '--format', 'json')
        if ($case.Version) { $options += '--catalog-version', $case.Version }
        $json = & $Program @Prefix catalog plan @options 2> $stderr
        if ($LASTEXITCODE -ne $case.Exit -or (Get-Item $stderr).Length -or $json -isnot [string] -or
            $json -match 'probe|stsampleprod001|japaneast|Standard_ZRS|widget-one' -or
            !(Test-Json -Json $json -SchemaFile $schema)) { throw "$Name invalid or unsafe plan JSON." }
        $result = $json | ConvertFrom-Json
        if ($case.Exit -eq 2) {
            if (($result.errorCodes -join ',') -cne 'ISK305') { throw "$Name missing version error." }
        } else {
            $edits = $result.groups[0].edits | ForEach-Object { "$($_.kind) $($_.path)" }
            if ($result.groups.Count -ne 1 -or $result.groups[0].status -cne 'matched' -or
                ($edits -join ',') -cne $case.Edits) { throw "$Name unexpected catalog edits." }
        }
        $json
    }
    $results | Set-Content "$Name-plans.jsonl" -Encoding utf8NoBOM
    Write-Host "$Name passed catalog plan text, JSON schema, exit codes 0/1/2 and non-disclosure checks."
}

function Test-CatalogReports([string]$Name, [string]$Program, [string[]]$Prefix, [string]$demo) {
    $catalogs = "$demo/catalogs"
    $null = New-Item -ItemType Directory -Path "$work/$catalogs"
    $null = & $Program @Prefix catalog scaffold "$demo/design.yaml" --output $catalogs
    if ($LASTEXITCODE) { throw "$Name failed catalog scaffolding." }
    $generated = & $Program @Prefix validate "$demo/design.yaml" --catalog $catalogs --format json
    if ($LASTEXITCODE) { throw "$Name failed to read its generated catalogs." }
    $match = ($generated -join " " | ConvertFrom-Json).catalogs
    if ($match.Count -ne 1 -or $match[0].status -cne 'matched' -or
        ($match[0].unregisteredPaths -join ',') -cne '/properties/capacity,/properties/publicAccess') {
        throw "$Name generated catalog changed API coverage."
    }
    $coverage = & $Program @Prefix catalog coverage "$demo/design.yaml" --catalog $catalogs --format json
    if ($LASTEXITCODE -ne 1) { throw "$Name accepted unedited display names." }
    $pending = ($coverage -join " " | ConvertFrom-Json)
    if ($pending.status -cne 'incomplete' -or $pending.groups.Count -ne 1 -or
        ($pending.groups[0].missingPaths -join ',') -cne '/properties/capacity,/properties/publicAccess') {
        throw "$Name failed missing display name check."
    }
    # Apply the exact YAML example shipped to users. Keep the generated header and source intact.
    $readme = Get-Content -LiteralPath "$root/packaging/README.md" -Raw
    $display = [regex]::Match($readme, '(?ms)^```yaml\r?\n(display:\r?\n.*?)^```').Groups[1].Value
    $draft = Get-Content -LiteralPath "$catalogs/001-widgets.catalog.yaml" -Raw
    if (!$display -or $draft -cnotmatch '(?m)^display:') { throw "$Name missing display section." }
    (($draft -csplit '(?m)^display:', 2)[0] + $display) | Set-Content "$demo/orders.yaml" -Encoding utf8NoBOM

    foreach ($case in @(
        @{ Design = "$demo/design.yaml"; Catalog = "$demo/orders.yaml"; Base = "$demo/orders"; Total = 2; Gaps = 2
           Labels = @{ '同時に受け付ける注文数' = '10'; '外部からのアクセス' = '許可しない' } }
        @{ Design = 'storage.yaml'; Catalog = 'storage.catalog.yaml'; Base = "$demo/storage"; Total = 7; Gaps = 4
           Labels = @{ '配置リージョン' = '東日本' } }
    )) {
        $inputArgs = @($case.Design, '--catalog', $case.Catalog)
        $coverage = & $Program @Prefix catalog coverage @inputArgs --format json
        $result = $coverage -join ' ' | ConvertFrom-Json
        if ($LASTEXITCODE -or $result.status -cne 'complete' -or $result.groups.Count -ne 1 -or
            $result.groups[0].totalPaths -ne $case.Total -or $result.groups[0].missingPaths.Count -ne 0) {
            throw "$Name failed complete display name check for $($case.Design)."
        }
        $base = $case.Base
        $diagnosis = & $Program @Prefix render @inputArgs --output "$base.xlsx" --json
        if ($LASTEXITCODE -or ($diagnosis -join ' ' | ConvertFrom-Json).catalogs[0].unregisteredPaths.Count -ne $case.Gaps) {
            throw "$Name failed Excel or API coverage check for $base."
        }
        $null = & $Program @Prefix render @inputArgs --format html --output "$base.html"
        if ($LASTEXITCODE) { throw "$Name failed HTML rendering for $base." }
        & "$PSScriptRoot/Test-LabelsDistribution.ps1" -Base $base -Labels $case.Labels
    }
    # A protected subtree may expose only its parent path and the mask.
    $protected = "$demo/protected"
    (Get-Content "$demo/design.yaml" -Raw).TrimEnd() + "`n        credentials: {probeChild: probeValue}" |
        Set-Content "$protected.yaml" -Encoding utf8NoBOM
    $null = New-Item -ItemType Directory -Path $protected
    $null = & $Program @Prefix catalog scaffold "$protected.yaml" --output $protected
    if ($LASTEXITCODE) { throw "$Name failed protected scaffold." }
    Test-CatalogPlan $Name $Program $Prefix $demo
    $catalog = Get-Content "$protected/001-widgets.catalog.yaml" -Raw
    $pending = & $Program @Prefix catalog coverage "$protected.yaml" --catalog $protected --format json
    if ($LASTEXITCODE -ne 1 -or '/properties/credentials' -cnotin ($pending | ConvertFrom-Json).groups[0].missingPaths) {
        throw "$Name failed protected coverage."
    }
    foreach ($format in 'xlsx','html') {
        $file = "$protected.$format"
        $diagnosis = & $Program @Prefix render "$protected.yaml" --catalog $protected --format $format --output $file --json
        if ($LASTEXITCODE) { throw "$Name failed protected $format rendering." }
        $text = if ($format -eq 'xlsx') { & "$PSScriptRoot/Read-WorkbookForDistribution.ps1" $file } else { Get-Content $file -Raw }
        if (($text -join "`n") -cnotmatch '(?:=|<strong>)\[MASKED\]' -or
            (@($catalog, $pending, $diagnosis) + $text) -cmatch 'probeChild|probeValue') {
            throw "$Name failed protected $format check."
        }
    }
    Write-Host "$Name passed catalog editing, report values, API coverage and protected fields."
}

function Test-OfflineDemo([string]$Name, [string]$Program, [string[]]$Prefix, [string]$demo) {
    $drift = Get-Content -LiteralPath "$demo/snapshot.json" -Raw | ConvertFrom-Json
    $drift.resources.orders.properties.capacity = 11
    $drift | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath "$demo/drift.json" -Encoding utf8NoBOM
    $cases = @(
        @{ Arguments = @('validate',"$demo/design.yaml",'--format','json'); Exit = 0
           Json = '{"valid":true,"diagnostics":[]}' }
        @{ Arguments = @('render',"$demo/design.yaml",'--format','html','--json','--output',"$demo/design.html"); Exit = 0
           Json = '{"valid":true,"diagnostics":[]}' }
        @{ Arguments = @('render','widgets.yaml','--format','html','--json','--output',"$Name.html"); Exit = 0
           Json = '{"valid":true,"diagnostics":[]}' }
        @{ Arguments = @('render','widgets.yaml','--format','test-spec','--json','--output',"$Name-tests.html"); Exit = 0
           Json = '{"valid":true,"diagnostics":[]}' }
        @{ Arguments = @('validate','widgets.yaml','--format','json'); Exit = 0
           Json = '{"valid":true,"diagnostics":[]}' }
        @{ Arguments = @('validate','invalid.yaml','--format','json'); Exit = 1
           Json = '{"valid":false,"diagnostics":[{"code":"ISK203","file":"invalid.yaml","message":"Expected string, found number.","path":"/version","line":1,"column":1,"resourceId":null,"expected":"string","actual":"number","suggestion":null,"severity":"error"}]}' }
        @{ Arguments = @('validate','does-not-exist.yaml','--format','json'); Exit = 2
           Json = '{"valid":false,"diagnostics":[{"code":"ISK001","file":"does-not-exist.yaml","message":"Cannot read local UTF-8 input.","path":"","line":null,"column":null,"resourceId":null,"expected":null,"actual":null,"suggestion":null,"severity":"error"}]}' }
        @{ Arguments = @('render','change-history.yaml','--catalog','storage.catalog.yaml','--json','--output',"$Name.xlsx"); Exit = 0
           Json = '{"valid":true,"diagnostics":[],"catalogs":[{"path":"/resources/0","status":"matched","file":"storage.catalog.yaml","catalogVersion":"2026.12","unregisteredPaths":["/location","/sku/name","/properties/minimumTlsVersion"]}],"catalogMode":"partial"}' }
    )
    foreach ($case in $cases) {
        $arguments = $case.Arguments
        $actual = & $Program @Prefix @arguments
        if ($LASTEXITCODE -ne $case.Exit -or ($actual -join "`n") -cne $case.Json) {
            throw "$Name $($arguments[0]) $($arguments[1]) failed the CLI contract (exit $LASTEXITCODE)."
        }
    }
    foreach ($case in @(
        @{ Design = "$demo/design.yaml"; Snapshot = "$demo/snapshot.json"; Exit = 0; Status = 'PASS'; Reason = 'match' }
        @{ Design = "$demo/design.yaml"; Snapshot = "$demo/drift.json"; Exit = 1; Status = 'FAIL'; Reason = 'valueMismatch' }
        @{ Design = 'widgets.yaml'; Snapshot = 'widgets.json'; Exit = 0; Status = 'PASS'; Reason = 'match' }
        @{ Design = 'storage.yaml'; Snapshot = 'storage.json'; Exit = 0; Status = 'PASS'; Reason = 'exists' }
        @{ Design = 'targets.yaml'; Snapshot = 'targets-drift.json'; Exit = 1; Status = 'FAIL'; Reason = 'notFound' }
        @{ Design = 'storage.yaml'; Snapshot = 'invalid.yaml'; Exit = 2; Status = 'ERROR'; Reason = 'invalidSnapshot' }
    )) {
        $actual = & $Program @Prefix test $case.Design --snapshot $case.Snapshot --format json
        $code = $LASTEXITCODE
        $report = ($actual -join "`n") | ConvertFrom-Json
        if ($code -ne $case.Exit -or $report.status -cne $case.Status -or $case.Reason -cnotin $report.checks.reason) {
            throw "$Name offline comparison failed ($($case.Status))."
        }
        # Preserve each ordered verdict, including reasons, paths and the exit code.
        "$code " + ($actual -join "`n") | Add-Content -LiteralPath "$Name-results.txt" -Encoding utf8NoBOM
    }
    $null = & $Program @Prefix test targets.yaml --snapshot targets-drift.json --baseline change-history.yaml --report "$Name-review.html" --evidence "$Name-evidence.json"
    if ($LASTEXITCODE -ne 1) { throw "$Name failed the review exit code contract." }
    $evidence = Get-Content -LiteralPath "$Name-evidence.json" -Raw | ConvertFrom-Json
    if ($evidence.result.summary.skip -ne 1 -or $evidence.result.summary.fail -ne 2 -or
        'storage-logs' -cnotin $evidence.design.changes.resourceId -or
        !(Select-String -LiteralPath "$Name-review.html" -SimpleMatch 'TAG-001' -Quiet)) {
        throw "$Name failed the test evidence contract."
    }
    $null = & $Program @Prefix test targets.yaml --snapshot targets-drift.json --baseline change-history.yaml `
        --report "$Name-labeled.html" --evidence "$Name-labeled.json" --catalog storage.catalog.yaml --catalog-version 2026.12
    if ($LASTEXITCODE -ne 1 -or
        (Get-FileHash "$Name-evidence.json").Hash -cne (Get-FileHash "$Name-labeled.json").Hash) {
        throw "$Name changed the verdict or evidence when adding report labels."
    }
    $html = Get-Content -LiteralPath "$Name-labeled.html" -Raw
    foreach ($item in 'Blob の匿名アクセス','/properties/allowBlobPublicAccess','TAG-001','$.tags.Owner','network-monitor','リソース全体','MON-001') {
        if (!$html.Contains($item)) { throw "$Name missing $item in review." }
    }
    if ($html -cmatch 'Standard_ZRS|許可しない|stsampleapp001') { throw "$Name disclosed design values in review." }
    $null = & $Program @Prefix test targets.yaml --snapshot targets-next.json --evidence "$Name-next.json"
    if ($LASTEXITCODE -ne 1) { throw "$Name failed the second comparison fixture." }
    $comparison = & $Program @Prefix compare-results "$Name-evidence.json" "$Name-next.json" --design targets.yaml --format json --report "$Name-comparison.html"
    if ($LASTEXITCODE -ne 1) { throw "$Name failed recorded results comparison." }
    $summary = ($comparison | ConvertFrom-Json).summary
    if ($summary.newFailures -ne 1 -or $summary.continuingFailures -ne 1 -or $summary.resolved -ne 1 -or
        $summary.unchangedPasses -ne 5 -or $summary.incomparable -ne 1 -or
        !(Select-String -LiteralPath "$Name-comparison.html" -SimpleMatch 'TAG-001' -Quiet)) {
        throw "$Name failed the comparison summary or HTML."
    }
    $comparison | Set-Content -LiteralPath "$Name-comparison.json" -Encoding utf8NoBOM
    # Both snapshots have the same totals but different failed checks. Reject a swapped input before rendering.
    $replay = @('compare-results', "$Name-evidence.json", "$Name-next.json", '--format', 'json',
        '--previous-design', 'targets.yaml', '--design', 'targets.yaml', '--before-snapshot', 'targets-drift.json')
    $verified = & $Program @Prefix @replay --after-snapshot targets-next.json
    if ($LASTEXITCODE -ne 1 -or $verified -cne $comparison) { throw "$Name changed the result during snapshot replay." }
    $rejected = & $Program @Prefix @replay --after-snapshot targets-drift.json --report "$Name-rejected.html" 2>"$Name-rejected.txt"
    if ($LASTEXITCODE -ne 2 -or $rejected -or (Test-Path "$Name-rejected.html") -or
        !(Select-String -LiteralPath "$Name-rejected.txt" -SimpleMatch -Pattern '--after-snapshot' -Quiet)) {
        throw "$Name did not stop a mismatched snapshot before reporting."
    }
    Test-ComparisonLabels $Name $Program $Prefix
    $null = & $Program @Prefix diff change-history.yaml targets.yaml --evidence "$Name-diff.json"
    if ($LASTEXITCODE -ne 0) { throw "$Name failed design comparison." }
    & "$PSScriptRoot/Test-DesignDiffDistribution.ps1" -Diff "$Name-diff.json" -Review "$Name-evidence.json"
    Test-ArrayReview $Name $Program $Prefix
    # A snapshot is not a valid binding. This must fail before requesting any credentials.
    $invalid = & $Program @Prefix test storage.yaml --azure storage.json --format json
    $code = $LASTEXITCODE
    $report = ($invalid -join "`n") | ConvertFrom-Json
    if ($code -ne 2 -or $report.status -cne 'ERROR' -or $report.checks[0].reason -cne 'invalidBindings') {
        throw "$Name failed Azure input validation."
    }
    $zip = [IO.Compression.ZipFile]::OpenRead("$work/$Name.xlsx")
    try {
        $reader = [IO.StreamReader]::new($zip.GetEntry('xl/workbook.xml').Open())
        try { $sheets = ([xml]$reader.ReadToEnd()).GetElementsByTagName('sheet','*') } finally { $reader.Dispose() }
        if ($sheets.Count -ne 6 -or $sheets[1].GetAttribute('name') -cne '変更履歴' -or
            $sheets[4].GetAttribute('name') -cne 'ストレージ アカウント') { throw "$Name workbook mismatch." }
    } finally { $zip.Dispose() }
    Test-ParameterPages $Name $Program $Prefix
    $design = Get-Content -LiteralPath "$work/$Name.html" -Raw -Encoding utf8
    $tests = Get-Content -LiteralPath "$work/$Name-tests.html" -Raw -Encoding utf8
    if (!$design.Contains('インフラ設計書') -or !$tests.Contains('テスト仕様書') -or
        !$design.Contains('/properties/featureEnabled') -or !$tests.Contains('/properties/featureEnabled')) {
        throw "$Name HTML documents mismatch."
    }
    Write-Host "$Name passed JSON, exit codes 0/1/2, offline comparison, XLSX and HTML checks."
}

function Test-ComparisonLabels([string]$Name, [string]$Program, [string[]]$Prefix) {
    $schema = "$root/schemas/result-comparison.schema.json"
    $storage = @('compare-results', "$Name-evidence.json", "$Name-next.json", '--design', 'targets.yaml', '--format', 'json')
    $labeled = & $Program @Prefix @storage --report "$Name-storage.html" --catalog storage.catalog.yaml --catalog-version 2026.12
    if ($LASTEXITCODE -ne 1 -or $labeled -cne (Get-Content "$Name-comparison.json" -Raw).TrimEnd() -or
        !(Test-Json -Json $labeled -SchemaFile $schema)) { throw "$Name changed the Storage comparison." }
    $page = [xml](Get-Content "$Name-storage.html" -Raw)
    foreach ($pair in @(
        @('newFailure', 'HTTPS の必須化', '/properties/supportsHttpsTrafficOnly'),
        @('continuingFailure', 'Blob の匿名アクセス', '/properties/allowBlobPublicAccess'),
        @('resolved', 'TAG-001', '$.tags.Owner'),
        @('incomparable', 'network-monitor', 'エラーまたは除外')
    )) {
        $section = $page.SelectSingleNode("//section[@id='$($pair[0])']").InnerText
        if (!$section.Contains($pair[1]) -or !$section.Contains($pair[2])) { throw "$Name failed $($pair[0])." }
    }
    if ($page.DocumentElement.InnerText -cmatch 'Standard_ZRS|許可しない|stsampleapp001') { throw "$Name exposed Storage values." }

    $copy = (Get-Content widgets.json -Raw).Replace('"capacity": 0', '"capacity": 10')
    $copy | Set-Content "$Name-next-widget.json" -Encoding utf8NoBOM
    $null = & $Program @Prefix test widgets.yaml --snapshot widgets.json --evidence "$Name-widget-a.json"
    if ($LASTEXITCODE) { throw "$Name failed the first widget test." }
    $null = & $Program @Prefix test widgets.yaml --snapshot "$Name-next-widget.json" --evidence "$Name-widget-b.json"
    if ($LASTEXITCODE -ne 1) { throw "$Name failed the second widget test." }
    $widget = @('compare-results', "$Name-widget-a.json", "$Name-widget-b.json", '--design', 'widgets.yaml', '--format', 'json')
    $plain = & $Program @Prefix @widget
    if ($LASTEXITCODE -ne 1 -or !(Test-Json -Json $plain -SchemaFile $schema)) { throw "$Name failed widget comparison." }
    $plain | Set-Content "$Name-widget-comparison.json" -Encoding utf8NoBOM
    $labeled = & $Program @Prefix @widget --report "$Name-widget.html" --catalog widgets.catalog.yaml
    if ($LASTEXITCODE -ne 1 -or $plain -cne $labeled) { throw "$Name changed the widget comparison." }
    $page = [xml](Get-Content "$Name-widget.html" -Raw)
    $failed = $page.SelectSingleNode("//section[@id='newFailure']").InnerText
    $passed = $page.SelectSingleNode("//section[@id='unchangedPass']").InnerText
    if (!$failed.Contains('容量') -or !$failed.Contains('/properties/capacity') -or
        !$passed.Contains('/properties/featureEnabled') -or $passed.Contains('容量')) { throw "$Name failed partial labels." }

    (Get-Content widgets.catalog.yaml -Raw).Replace('required: true', 'sensitive: true') |
        Set-Content "$Name-sensitive.yaml" -Encoding utf8NoBOM
    $sensitive = & $Program @Prefix @widget --report "$Name-sensitive.html" --catalog "$Name-sensitive.yaml"
    if ($LASTEXITCODE -ne 1 -or $plain -cne $sensitive -or (Get-Content "$Name-sensitive.html" -Raw).Contains('容量')) {
        throw "$Name failed sensitive labels."
    }
    $invalid = & $Program @Prefix @widget --report "$Name-invalid.html" --catalog widgets.catalog.yaml `
        --catalog-version probeAbsent 2> "$Name-invalid.stderr"
    if ($LASTEXITCODE -ne 2 -or $invalid -or (Test-Path "$Name-invalid.html") -or
        !(Get-Item "$Name-invalid.stderr").Length -or (Get-Content "$Name-invalid.stderr" -Raw).Contains('probeAbsent')) {
        throw "$Name failed catalog version handling."
    }
}

function Test-ParameterPages([string]$Name, [string]$Program, [string[]]$Prefix) {
    $file = "$Name-targets.xlsx"
    $null = & $Program @Prefix render targets.yaml --catalog storage.catalog.yaml --output $file
    if ($LASTEXITCODE) { throw "$Name failed to render the multi-target workbook." }
    $zip = [IO.Compression.ZipFile]::OpenRead("$work/$file")
    try {
        $reader = [IO.StreamReader]::new($zip.GetEntry('xl/workbook.xml').Open())
        try { $names = ([xml]$reader.ReadToEnd()).workbook.definedNames.definedName } finally { $reader.Dispose() }
    } finally { $zip.Dispose() }
    $area = $names | Where-Object { $_.name -ceq '_xlnm.Print_Area' -and $_.InnerText.Contains('ストレージ アカウント') }
    $pages = $area.InnerText -split ','
    if ($pages.Count -ne 2) { throw "$Name expected separate print areas for the two storage accounts." }
    $rows = & "$PSScriptRoot/Read-WorkbookForDistribution.ps1" $file
    $ids = 'storage-app','storage-logs'
    for ($i = 0; $i -lt $ids.Count; $i++) {
        if ($pages[$i] -notmatch '\$A\$(\d+):\$D\$\d+$') { throw "$Name invalid parameter area." }
        $first = $Matches[1]
        if (!($rows -clike "A$first=リソース名*D$first=$($ids[$i])")) { throw "$Name missing identity on parameter page." }
    }
}

function Test-ArrayReview([string]$Name, [string]$Program, [string[]]$Prefix) {
    $base = "$Name-routes"
    $null = & $Program @Prefix diff keyed-arrays-before.yaml keyed-arrays.yaml --evidence "$base-diff.json"
    if ($LASTEXITCODE) { throw "$Name failed keyed diff." }
    $null = & $Program @Prefix test keyed-arrays.yaml --snapshot keyed-arrays.json --baseline keyed-arrays-before.yaml --report "$base.html" --evidence "$base.json"
    if ($LASTEXITCODE) { throw "$Name failed reordered array comparison." }
    $diff = Get-Content -LiteralPath "$base-diff.json" -Raw | ConvertFrom-Json
    $test = Get-Content -LiteralPath "$base.json" -Raw | ConvertFrom-Json
    $changes = $diff.design.changes
    if ($changes.Count -ne 1 -or $changes[0].kind -cne 'changed' -or $changes[0].area -cne 'expected' -or
        $changes[0].path -cne '/properties/routes/1/capacity' -or $test.result.summary.pass -ne 6 -or
        ($diff.design | ConvertTo-Json -Depth 10) -cne ($test.design | ConvertTo-Json -Depth 10) -or
        !(Select-String -LiteralPath "$base.html" -SimpleMatch $changes[0].path -Quiet)) {
        throw "$Name failed keyed design review."
    }
    $duplicate = Get-Content -LiteralPath 'keyed-arrays.json' -Raw | ConvertFrom-Json
    $routes = $duplicate.resources.delivery.properties.routes
    $routes[1].name = $routes[0].name
    $duplicate | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath "$base-duplicate.json" -Encoding utf8NoBOM
    $invalid = & $Program @Prefix test keyed-arrays.yaml --snapshot "$base-duplicate.json" --format json
    $code = $LASTEXITCODE
    $result = ($invalid -join "`n") | ConvertFrom-Json
    if ($code -ne 2 -or $result.status -cne 'ERROR' -or 'duplicateArrayKey' -cnotin $result.checks.reason -or
        $invalid -cmatch 'east|west') { throw "$Name failed duplicate key handling." }
    foreach ($format in 'html','test-spec','xlsx') {
        $file = if ($format -eq 'xlsx') { "$base.xlsx" } else { "$base-$format.html" }
        $null = & $Program @Prefix render keyed-arrays.yaml --format $format --output $file
        if ($LASTEXITCODE) { throw "$Name failed keyed $format rendering." }
        if ($format -eq 'xlsx') {
            $zip = [IO.Compression.ZipFile]::OpenRead("$work/$file")
            try {
                $reader = [IO.StreamReader]::new($zip.GetEntry('xl/sharedStrings.xml').Open())
                try { $text = $reader.ReadToEnd() } finally { $reader.Dispose() }
            } finally { $zip.Dispose() }
        } else {
            $text = Get-Content -LiteralPath $file -Raw -Encoding utf8
        }
        if (!$text.Contains('順序不問') -or !$text.Contains('/properties/routes<') -or !$text.Contains('>name<') -or
            $text -cmatch 'east|west') { throw "$Name failed keyed $format rule or masking check." }
    }
    if (Select-String -LiteralPath "$base-diff.json","$base.json","$base.html" -Pattern 'east|west' -CaseSensitive -Quiet) {
        throw "$Name disclosed a matching value."
    }
    Write-Host "$Name passed keyed comparison, design diff, evidence and rule display."
}

function Test-InstalledTool {
    dotnet tool install --global infraspeckit --version $version --source $feed
    if ($LASTEXITCODE) { throw 'Local tool install failed.' }
    $shim = if ($IsWindows) { 'infraspeckit.exe' } else { 'infraspeckit' }
    Test-Contract 'global' "$work/home/.dotnet/tools/$shim" @()
}

function Assert-SameResults([string]$Name) {
    foreach ($file in 'results.txt','evidence.json','comparison.json','widget-comparison.json','diff.json','routes.json','routes-diff.json','plans.jsonl','history.json','history.html','history.md',
        'design-review.html','design-review.md','design-review-test.html','design-review-cells.txt') {
        if ((Get-FileHash -LiteralPath "$Name-$file").Hash -ne (Get-FileHash -LiteralPath "global-$file").Hash) {
            throw "$Name and installed Tool disagree on $file."
        }
    }
    Write-Host "$Name matched the installed Tool on offline results, exits and review evidence."
}

$work = [IO.Directory]::CreateTempSubdirectory('infraspeckit-').FullName
$settings = @{
    DOTNET_CLI_HOME = "$work/home"; NUGET_PACKAGES = "$work/packages"
    DOTNET_BUNDLE_EXTRACT_BASE_DIR = "$work/extract"; DOTNET_NOLOGO = '1'
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'; DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
}
$old = @{}
Push-Location $work
try {
    foreach ($key in $settings.Keys) {
        $old[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $settings[$key])
    }
    foreach ($file in 'widgets.yaml','widgets-retry.yaml','invalid.yaml','change-history.yaml','catalogs/storage.catalog.yaml','catalogs/widgets.catalog.yaml',
        'keyed-arrays.yaml','keyed-arrays-before.yaml','offline/keyed-arrays.json','offline/widgets.json',
        'storage.yaml','targets.yaml','offline/storage.json','offline/storage.bindings.json','offline/targets-drift.json','offline/targets-next.json') {
        Copy-Item -LiteralPath "$root/samples/$file" -Destination $work
    }
    if ($Mode -eq 'Tool' -or $CompareTool) {
        Copy-Item -LiteralPath "$root/global.json" -Destination $work
        $sdk = dotnet --version
        if ($LASTEXITCODE -or $sdk -notlike '10.*') { throw 'The tool check requires SDK 10.' }
    }
    if ($Mode -eq 'Tool') {
        # Select the SDK via global.json, even when the system dnx wrapper prefers a newer SDK.
        Test-Contract 'dnx' 'dotnet' @('dnx',"infraspeckit@$version",'--source',$feed,'--')
        Test-InstalledTool
        Assert-SameResults 'dnx'
    } else {
        if (!$Rid -or $Rid -cnotin $manifest.runtimes.Keys) { throw 'Supply the native -Rid.' }
        $hostOS = [Runtime.InteropServices.RuntimeInformation]::OSDescription
        $hostCPU = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture
        Write-Host "$Rid $Mode, commit $($manifest.commit), host $hostOS ($hostCPU), bundled runtime $($manifest.runtimes[$Rid])"
        $bin = if ($Rid.StartsWith('win-')) { 'infraspeckit.exe' } else { 'infraspeckit' }
        $archive = "infraspeckit-$version-$Rid.zip"
        if ($Mode -eq 'Container') {
            if (!$IsLinux -or $Rid -notlike 'linux-*') { throw 'Container checks require native Linux.' }
            $image = 'mcr.microsoft.com/dotnet/runtime-deps:10.0-noble'
            $cpu = if ($Rid -eq 'linux-x64') { 'x86_64' } else { 'aarch64' }
            $owner = "$(id -u):$(id -g)"
            if ($owner -notmatch '^\d+:\d+$') { throw 'Cannot identify the Linux runner user.' }
            $container = @('run','--rm','--network=none','--user',$owner,'--env','HOME=/tmp',
                '--volume',"${work}:/work",'--workdir','/work','--env','DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp/bundle')
            $noDotnet = 'if command -v dotnet || [ -d /usr/share/dotnet ] || [ -d /usr/lib/dotnet ] || [ -d /usr/local/share/dotnet ]; then exit 99; fi; '
            # Only the extraction step needs the runner's unzip and the read-only feed.
            $extract = @'
. /etc/os-release
echo "Standalone environment: $PRETTY_NAME $(uname -m) $(getconf GNU_LIBC_VERSION), no dotnet"
test "$ID" = ubuntu && test "$VERSION_ID" = 24.04 || exit 1
test "$(uname -m)" = "$2"
test "$(getconf GNU_LIBC_VERSION)" = "glibc 2.39"
cd /feed
grep -F "  $1" SHA256SUMS | sha256sum -c -
/tmp/unzip -q "$1" -d /work/package
'@
            & docker @container --volume "${feed}:/feed:ro" --mount 'type=bind,src=/usr/bin/unzip,dst=/tmp/unzip,readonly' `
                $image sh -ec ($noDotnet + $extract.ReplaceLineEndings("`n")) sh $archive $cpu
            if ($LASTEXITCODE) { throw "$Rid failed environment, checksum or extraction checks." }
        } else {
            [IO.Compression.ZipFile]::ExtractToDirectory("$feed/$archive", "$work/package")
        }
        foreach ($item in $bin, 'README.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'DOTNET-LICENSE.txt', 'DOTNET-THIRD-PARTY-NOTICES.txt') {
            if (!(Test-Path -LiteralPath "$work/package/$item" -PathType Leaf) -or
                !(Get-Item -LiteralPath "$work/package/$item").Length) { throw "Missing or empty $item." }
        }
        foreach ($doc in 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'packaging/README.md') {
            $leaf = Split-Path $doc -Leaf
            $source = [IO.File]::ReadAllText("$root/$doc").ReplaceLineEndings()
            if ([IO.File]::ReadAllText("$work/package/$leaf").ReplaceLineEndings() -cne $source) {
                throw "Unexpected $leaf in the standalone package."
            }
        }
        # Execute a copy of the binary alone, away from the package and SDK build folders.
        Copy-Item -LiteralPath "$work/package/$bin" -Destination $work
        if (!$IsWindows) {
            chmod +x "$work/$bin"
            if ($LASTEXITCODE) { throw 'Cannot set executable bit.' }
        }
        if ($Mode -eq 'Container') {
            $prefix = $container + @($image,'sh','-ec',($noDotnet + 'exec ./infraspeckit "$@"'),'sh')
            Test-Contract $Rid 'docker' $prefix
        } else {
            Test-Contract $Rid "$work/$bin" @()
        }
        if ($CompareTool) {
            # The Tool runs on the host, after the standalone run (including the SDK-free container).
            $info = dotnet --info
            if ($LASTEXITCODE -or !($info -match "^\s*RID:\s+$Rid\s*$")) { throw "Expected host SDK for $Rid." }
            Test-InstalledTool
            Assert-SameResults $Rid
        }
        Write-Host "$Rid passed $Mode for $($manifest.commit) (Tool comparison: $CompareTool)."
    }
} finally {
    Pop-Location
    foreach ($key in $old.Keys) { [Environment]::SetEnvironmentVariable($key, $old[$key]) }
    # Only dispose the unique temporary directory created by this invocation.
    if ([IO.Path]::GetDirectoryName($work) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
        [IO.Path]::GetFileName($work).StartsWith('infraspeckit-')) {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
