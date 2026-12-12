#requires -Version 7.0
[CmdletBinding()]
param([switch]$Write)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$ledgerPath = Join-Path $root 'docs/dependencies.md'
$noticesPath = Join-Path $root 'THIRD-PARTY-NOTICES.md'

$licenses = @{
    'azure-sdk' = 'MIT'
    'microsoft-identity' = 'MIT'
    'closedxml' = 'MIT'
    'open-xml-sdk' = 'MIT'
    'excel-number-format' = 'MIT'
    'rbush' = 'MIT'
    'six-labors-fonts' = 'Apache-2.0'
    'humanizer' = 'MIT'
    'json-everything' = 'MIT'
    'command-line' = 'MIT'
    'yaml' = 'MIT'
    'application-insights' = 'MIT'
    'dotnet-runtime' = 'MIT'
    'testfx' = 'MIT'
    'xunit' = 'Apache-2.0'
}

# Reviewed notice section and purpose. Versions and license expressions come from restore.
$reviewed = @{
    'Azure.Identity' = 'azure-sdk', 'Azure CLI による明示的な認証'
    'Azure.Core' = 'azure-sdk', 'Azure 認証と SDK の共通機能'
    'System.ClientModel' = 'azure-sdk', 'クライアントの共通基盤'
    'Microsoft.Identity.Client' = 'microsoft-identity', 'Microsoft ID プラットフォーム認証'
    'Microsoft.Identity.Client.Extensions.Msal' = 'microsoft-identity', '認証キャッシュの連携'
    'Microsoft.IdentityModel.Abstractions' = 'microsoft-identity', '認証ライブラリの共通インターフェイス'
    'Microsoft.Extensions.Configuration.Abstractions' = 'dotnet-runtime', '構成の抽象化'
    'Microsoft.Extensions.DependencyInjection.Abstractions' = 'dotnet-runtime', '依存性注入の抽象化'
    'Microsoft.Extensions.Diagnostics.Abstractions' = 'dotnet-runtime', '診断の抽象化'
    'Microsoft.Extensions.FileProviders.Abstractions' = 'dotnet-runtime', 'ファイル参照の抽象化'
    'Microsoft.Extensions.Hosting.Abstractions' = 'dotnet-runtime', 'ホストの抽象化'
    'Microsoft.Extensions.Logging.Abstractions' = 'dotnet-runtime', 'ログの抽象化'
    'Microsoft.Extensions.Options' = 'dotnet-runtime', 'オプションの管理'
    'Microsoft.Extensions.Primitives' = 'dotnet-runtime', '変更通知などの共通型'
    'System.Memory.Data' = 'dotnet-runtime', 'バイナリデータ型'
    'System.Security.Cryptography.ProtectedData' = 'dotnet-runtime', '認証キャッシュのデータ保護'
    'ClosedXML' = 'closedxml', 'Excel パラメータシートの生成'
    'ClosedXML.Parser' = 'closedxml', 'Excel 数式の解析基盤'
    'DocumentFormat.OpenXml' = 'open-xml-sdk', 'Office Open XML 文書の読み書き'
    'DocumentFormat.OpenXml.Framework' = 'open-xml-sdk', 'Open XML SDK の共通基盤'
    'ExcelNumberFormat' = 'excel-number-format', 'Excel 表示形式の処理'
    'RBush.Signed' = 'rbush', 'セル範囲の空間索引'
    'SixLabors.Fonts' = 'six-labors-fonts', 'フォントの読み込みと文字の計測'
    'System.IO.Packaging' = 'dotnet-runtime', 'Office Open XML パッケージの処理'
    'Humanizer.Core' = 'humanizer', '文字列の整形'
    'Json.More.Net' = 'json-everything', 'JSON 操作の拡張'
    'JsonPath.Net' = 'json-everything', '保存 JSON に対する追加確認のパス評価'
    'JsonPointer.Net' = 'json-everything', 'JSON Pointer による参照解決'
    'JsonSchema.Net' = 'json-everything', '仕様と診断のスキーマ検証'
    'System.CommandLine' = 'command-line', 'CLI の引数解析'
    'YamlDotNet' = 'yaml', 'YAML のイベント解析'
    'Microsoft.ApplicationInsights' = 'application-insights', 'テスト基盤のテレメトリ用 SDK'
    'Microsoft.Bcl.AsyncInterfaces' = 'dotnet-runtime', '非同期処理のインターフェイス'
    'Microsoft.Testing.Extensions.Telemetry' = 'testfx', 'テスト基盤のテレメトリ拡張'
    'Microsoft.Testing.Extensions.TrxReport.Abstractions' = 'testfx', 'TRX レポート用の型'
    'Microsoft.Testing.Platform' = 'testfx', 'テスト実行基盤'
    'Microsoft.Testing.Platform.MSBuild' = 'testfx', 'テスト実行基盤と MSBuild の連携'
    'Microsoft.Win32.Registry' = 'dotnet-runtime', 'Windows レジストリ API'
    'System.Security.AccessControl' = 'dotnet-runtime', 'アクセス制御用の型'
    'xunit.analyzers' = 'xunit', 'テストコードの静的解析'
    'xunit.v3.assert' = 'xunit', 'アサーション'
    'xunit.v3.common' = 'xunit', 'テストとランナーの共通型'
    'xunit.v3.core.mtp-v2' = 'xunit', 'Microsoft.Testing.Platform v2 との連携'
    'xunit.v3.extensibility.core' = 'xunit', 'テスト検出と実行の拡張 API'
    'xunit.v3.mtp-v2' = 'xunit', 'xUnit v3 テストフレームワーク'
    'xunit.v3.runner.common' = 'xunit', 'テストランナーの共通処理'
    'xunit.v3.runner.inproc.console' = 'xunit', 'プロセス内コンソールランナー'
}

function Get-RestoredPackages {
    $solution = [xml](Get-Content -LiteralPath (Join-Path $root 'InfraSpecKit.slnx') -Raw)
    foreach ($project in $solution.SelectNodes('//Project[@Path]')) {
        $path = $project.Path.Replace('\', '/')
        $assetsPath = Join-Path $root (Split-Path -Parent $path) 'obj/project.assets.json'
        $assets = Get-Content -LiteralPath $assetsPath -Raw | ConvertFrom-Json -AsHashtable
        $direct = foreach ($framework in $assets.project.frameworks.Values) {
            $framework.dependencies.Keys
        }

        foreach ($key in $assets.libraries.Keys) {
            $package = $assets.libraries[$key]
            if ($package.type -ne 'package') { continue }
            $id, $version = $key.Split('/')
            $spec = foreach ($folder in $assets.packageFolders.Keys) {
                $file = Join-Path $folder $package.path ($id.ToLowerInvariant() + '.nuspec')
                if (Test-Path -LiteralPath $file -PathType Leaf) {
                    ([xml](Get-Content -LiteralPath $file -Raw)).package.metadata
                    break
                }
            }
            if (!$spec -or $spec.id -ne $id -or $spec.version -ne $version) {
                throw "Missing or mismatched nuspec for $key. Run dotnet restore."
            }
            $license = $spec.license.InnerText
            if ($key -ceq 'System.Security.Cryptography.ProtectedData/4.5.0' -and !$spec.license) {
                # This legacy nuspec has only a licenseUrl. Pin the reviewed files from this exact package.
                $dir = Split-Path -Parent $file
                if ((Get-FileHash -LiteralPath "$dir/LICENSE.TXT").Hash -ne 'D7A68596AB69B06F51CA278A6545148E4269A9381C26D597C13DF5D88E08CF5B' -or
                    (Get-FileHash -LiteralPath "$dir/THIRD-PARTY-NOTICES.TXT").Hash -ne '7864A01E2FDEF7E8FDF81B906EFB1466F083206AFFEA7BA7E6DADEA429754765') {
                    throw "Unexpected license or notices for $key."
                }
                $license = 'MIT'
            } elseif ($spec.license.type -ne 'expression') {
                throw "Review the license file or missing license for $key before updating notices."
            }
            [pscustomobject]@{
                Key = $key
                Id = $id
                Version = $version
                License = $license
                Product = $path -notlike 'tests/*'
                Direct = $direct -contains $id
            }
        }
    }
}

function Sync-Table([string]$Path, [string[]]$Lines) {
    $text = [IO.File]::ReadAllText($Path).Replace("`r`n", "`n")
    $begin = '<!-- nuget:begin -->'
    $end = '<!-- nuget:end -->'
    $start = $text.IndexOf($begin, [StringComparison]::Ordinal)
    $stop = $text.IndexOf($end, [StringComparison]::Ordinal)
    if ($start -lt 0 -or $stop -lt $start -or $start -ne $text.LastIndexOf($begin, [StringComparison]::Ordinal) -or
        $stop -ne $text.LastIndexOf($end, [StringComparison]::Ordinal)) {
        throw "Expected one NuGet table in $Path"
    }
    $updated = $text.Substring(0, $start) + $begin + "`n" + ($Lines -join "`n") + "`n" + $text.Substring($stop)
    if ($updated -cne $text) {
        if (!$Write) { throw "Outdated $Path. Review the packages and run scripts/Sync-DependencyDocs.ps1 -Write." }
        [IO.File]::WriteAllText($Path, $updated)
        Write-Host "Updated $Path"
    }
}

$packages = @(Get-RestoredPackages | Group-Object Key)
if (!$packages.Count) { throw 'No restored packages. Check the solution and run dotnet restore.' }
$keys = [string[]]$packages.Name
[Array]::Sort($keys, [StringComparer]::Ordinal)
$byKey = @{}
foreach ($package in $packages) { $byKey[$package.Name] = $package.Group }

$ledger = @('| NuGet パッケージ | バージョン | 範囲 | 参照 | ライセンス | 用途 |', '| --- | --- | --- | --- | --- | --- |')
$index = @('| Package | Version | License | Attribution |', '| --- | --- | --- | --- |')
$notices = Get-Content -LiteralPath $noticesPath -Raw
foreach ($key in $keys) {
    $uses = $byKey[$key]
    $p = $uses[0]
    $id = $p.Id
    $license = $p.License
    if (!$reviewed.ContainsKey($id)) { throw "Review new package $key ($license). Add its attribution and purpose." }
    $section, $purpose = $reviewed[$id]
    if ($id -eq 'ClosedXML' -and $notices -cnotmatch '(?ms)^## OFL-1\.1\r?\n.*?^~~~text\r?\nCopyright 2013 The Carlito Project Authors.*?^SIL OPEN FONT LICENSE Version 1\.1.*?^~~~\r?$') {
        throw 'Review embedded CarlitoBare font notices for ClosedXML.'
    }
    $expected = $licenses[$section]
    if (@($uses | Where-Object { $_.License -cne $expected }).Count) {
        throw "Review license change for $key. Expected $expected, found $($uses.License -join ', ')."
    }
    $heading = [regex]::Escape($section)
    $terms = [regex]::Escape($license)
    if ($notices -cnotmatch "(?ms)^### $heading\r?\n(?:(?!^##).)*(?:Copyright|©)" -or
        $notices -cnotmatch "(?ms)^## $terms\r?\n\s*~~~text\r?\n(?:(?!^~~~|^##).)+^~~~\r?$") {
        throw "Missing attribution or license section for $key in THIRD-PARTY-NOTICES.md"
    }
    $scope = if ($uses.Product -contains $true) { '製品' } else { 'テスト専用' }
    $kind = if ($uses.Direct -contains $true) { '直接' } else { '推移' }
    $ledger += "| [$id](https://www.nuget.org/packages/$key) | $($p.Version) | $scope | $kind | $license | $purpose |"
    $index += "| $id | $($p.Version) | $license | [$section](#$section) |"
}
$unused = @($reviewed.Keys | Where-Object { $_ -notin $packages.Group.Id })
if ($unused.Count) { throw "Remove unused package reviews and check shared notices: $($unused -join ', ')" }
Sync-Table $ledgerPath $ledger
Sync-Table $noticesPath $index
Write-Host "Checked $($keys.Count) NuGet package versions."
