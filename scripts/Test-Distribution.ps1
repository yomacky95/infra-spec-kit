#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$Candidates = 'artifacts/candidates',
    [ValidateSet('Tool','Native','Container')][string]$Mode = 'Tool',
    [string]$Rid
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false # Exit codes 1 and 2 are test cases.
$root = Split-Path -Parent $PSScriptRoot
$feed = (Resolve-Path -LiteralPath $Candidates).Path
$manifest = & "$PSScriptRoot/Read-Distribution.ps1" -Candidates $feed
$version = $manifest.version

function Test-Contract([string]$Name, [string]$Program, [string[]]$Prefix) {
    $identity = & $Program @Prefix --version
    if ($LASTEXITCODE -ne 0 -or $identity -cne "$version+$($manifest.commit)") {
        throw "$Name failed version check for $version."
    }
    $demo = "$Name-demo"
    # Keep the host user as directory owner for cleanup after Linux container checks.
    $null = New-Item -ItemType Directory -Path "$work/$demo"
    $null = & $Program @Prefix init --output $demo
    if ($LASTEXITCODE -ne 0) { throw "$Name failed to initialize an offline demo." }
    $initial = (Get-FileHash -LiteralPath "$work/$demo/design.yaml","$work/$demo/snapshot.json").Hash
    $null = & $Program @Prefix init --output $demo 2>$null
    $code = $LASTEXITCODE
    $again = (Get-FileHash -LiteralPath "$work/$demo/design.yaml","$work/$demo/snapshot.json").Hash
    if ($code -ne 2 -or $initial[0] -cne $again[0] -or $initial[1] -cne $again[1]) { throw "$Name failed init overwrite protection." }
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
    $coverage = & $Program @Prefix catalog coverage storage.yaml --catalog storage.catalog.yaml --format json
    if ($LASTEXITCODE -or ($coverage -join " " | ConvertFrom-Json).status -cne 'complete') {
        throw "$Name failed complete display name check."
    }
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
    }
    $null = & $Program @Prefix test targets.yaml --snapshot targets-drift.json --baseline change-history.yaml --report "$Name-review.html" --evidence "$Name-evidence.json"
    if ($LASTEXITCODE -ne 1) { throw "$Name failed the review exit code contract." }
    $evidence = Get-Content -LiteralPath "$Name-evidence.json" -Raw | ConvertFrom-Json
    if ($evidence.result.summary.skip -ne 1 -or $evidence.result.summary.fail -ne 2 -or
        'storage-logs' -cnotin $evidence.design.changes.resourceId -or
        !(Select-String -LiteralPath "$Name-review.html" -SimpleMatch 'TAG-001' -Quiet)) {
        throw "$Name failed the test evidence contract."
    }
    $null = & $Program @Prefix diff change-history.yaml targets.yaml --evidence "$Name-diff.json"
    if ($LASTEXITCODE -ne 0 -or (Get-Content -LiteralPath "$Name-diff.json" -Raw | ConvertFrom-Json).source -cne 'design') {
        throw "$Name failed design comparison."
    }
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
    $design = Get-Content -LiteralPath "$work/$Name.html" -Raw -Encoding utf8
    $tests = Get-Content -LiteralPath "$work/$Name-tests.html" -Raw -Encoding utf8
    if (!$design.Contains('インフラ設計書') -or !$tests.Contains('テスト仕様書') -or
        !$design.Contains('/properties/featureEnabled') -or !$tests.Contains('/properties/featureEnabled')) {
        throw "$Name HTML documents mismatch."
    }
    Write-Host "$Name passed JSON, exit codes 0/1/2, offline comparison, XLSX and HTML checks."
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
    foreach ($file in 'widgets.yaml','invalid.yaml','change-history.yaml','catalogs/storage.catalog.yaml',
        'keyed-arrays.yaml','keyed-arrays-before.yaml','offline/keyed-arrays.json','offline/widgets.json',
        'storage.yaml','targets.yaml','offline/storage.json','offline/targets-drift.json') {
        Copy-Item -LiteralPath "$root/samples/$file" -Destination $work
    }
    if ($Mode -eq 'Tool') {
        Copy-Item -LiteralPath "$root/global.json" -Destination $work
        $sdk = dotnet --version
        if ($LASTEXITCODE -or $sdk -notlike '10.*') { throw 'The tool check requires SDK 10.' }
        # Select the SDK via global.json, even when the system dnx wrapper prefers a newer SDK.
        Test-Contract 'dnx' 'dotnet' @('dnx',"infraspeckit@$version",'--source',$feed,'--')
        dotnet tool install --global infraspeckit --version $version --source $feed
        if ($LASTEXITCODE) { throw 'Local tool install failed.' }
        $shim = if ($IsWindows) { 'infraspeckit.exe' } else { 'infraspeckit' }
        Test-Contract 'global' "$work/home/.dotnet/tools/$shim" @()
    } else {
        if (!$Rid -or !$manifest.runtimes.Contains($Rid)) { throw 'Supply the native -Rid.' }
        $bin = if ($Rid.StartsWith('win-')) { 'infraspeckit.exe' } else { 'infraspeckit' }
        [IO.Compression.ZipFile]::ExtractToDirectory("$feed/infraspeckit-$version-$Rid.zip", "$work/package")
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
            if (!$IsLinux -or $Rid -notlike 'linux-*') { throw 'Container checks require native Linux.' }
            $image = 'mcr.microsoft.com/dotnet/runtime-deps:10.0-noble'
            $prefix = @('run','--rm','--network=none','--volume',"${work}:/work",'--workdir','/work',
                '--env','DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp/bundle',$image,'sh','-ec',
                'if command -v dotnet || test -d /usr/share/dotnet; then exit 99; fi; exec ./infraspeckit "$@"','sh')
            Test-Contract $Rid 'docker' $prefix
        } else {
            Test-Contract $Rid "$work/$bin" @()
        }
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
