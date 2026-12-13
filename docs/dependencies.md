# NuGet 依存ライブラリ

[バージョンの指定](../Directory.Packages.props)と、復元後に実際に使われるパッケージを区別して管理する。下表のパッケージ名から該当版の NuGet ページを開ける。著作権表示とライセンス条文は [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) を参照。

## 復元されたパッケージ

単体版にはこの一覧とは別に SDK が取得する `Microsoft.NETCore.App.Runtime.<RID>` が含まれる。通常の復元ではこの配布用ランタイムを製品の PackageReference に追加しない。[候補生成手順](distribution.md)で実際の同梱版と MIT 表示を検査し、各版の LICENSE.TXT と THIRD-PARTY-NOTICES.TXT を ZIP に収録する。

ソリューション内で同じ ID とバージョンをまとめた。「製品」は src 配下のプロジェクトで解決される依存、「テスト専用」は tests 配下のみで解決される依存。「直接」は少なくとも1プロジェクトが直接参照するもの、「推移」は他のパッケージを通じてのみ参照するもの。実際のバイナリ同梱範囲は配布形式によって変わる。

<!-- nuget:begin -->
| NuGet パッケージ | バージョン | 範囲 | 参照 | ライセンス | 用途 |
| --- | --- | --- | --- | --- | --- |
| [Azure.Core](https://www.nuget.org/packages/Azure.Core/1.53.0) | 1.53.0 | 製品 | 推移 | MIT | Azure 認証と SDK の共通機能 |
| [Azure.Identity](https://www.nuget.org/packages/Azure.Identity/1.21.0) | 1.21.0 | 製品 | 直接 | MIT | Azure CLI による明示的な認証 |
| [ClosedXML.Parser](https://www.nuget.org/packages/ClosedXML.Parser/2.0.0) | 2.0.0 | 製品 | 推移 | MIT | Excel 数式の解析基盤 |
| [ClosedXML](https://www.nuget.org/packages/ClosedXML/0.105.1) | 0.105.1 | 製品 | 直接 | MIT | Excel パラメータシートの生成 |
| [DocumentFormat.OpenXml.Framework](https://www.nuget.org/packages/DocumentFormat.OpenXml.Framework/3.1.1) | 3.1.1 | 製品 | 推移 | MIT | Open XML SDK の共通基盤 |
| [DocumentFormat.OpenXml](https://www.nuget.org/packages/DocumentFormat.OpenXml/3.1.1) | 3.1.1 | 製品 | 推移 | MIT | Office Open XML 文書の読み書き |
| [ExcelNumberFormat](https://www.nuget.org/packages/ExcelNumberFormat/1.1.0) | 1.1.0 | 製品 | 推移 | MIT | Excel 表示形式の処理 |
| [Humanizer.Core](https://www.nuget.org/packages/Humanizer.Core/3.0.1) | 3.0.1 | 製品 | 推移 | MIT | 文字列の整形 |
| [Json.More.Net](https://www.nuget.org/packages/Json.More.Net/2.2.0) | 2.2.0 | 製品 | 推移 | MIT | JSON 操作の拡張 |
| [JsonPath.Net](https://www.nuget.org/packages/JsonPath.Net/2.2.0) | 2.2.0 | 製品 | 直接 | MIT | 保存 JSON に対する追加確認のパス評価 |
| [JsonPointer.Net](https://www.nuget.org/packages/JsonPointer.Net/6.0.1) | 6.0.1 | 製品 | 直接 | MIT | JSON Pointer による参照解決 |
| [JsonSchema.Net](https://www.nuget.org/packages/JsonSchema.Net/8.0.5) | 8.0.5 | 製品 | 直接 | MIT | 仕様と診断のスキーマ検証 |
| [Microsoft.ApplicationInsights](https://www.nuget.org/packages/Microsoft.ApplicationInsights/2.23.0) | 2.23.0 | テスト専用 | 推移 | MIT | テスト基盤のテレメトリ用 SDK |
| [Microsoft.Bcl.AsyncInterfaces](https://www.nuget.org/packages/Microsoft.Bcl.AsyncInterfaces/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | 非同期処理のインターフェイス |
| [Microsoft.Extensions.Configuration.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | 構成の抽象化 |
| [Microsoft.Extensions.DependencyInjection.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | 依存性注入の抽象化 |
| [Microsoft.Extensions.Diagnostics.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | 診断の抽象化 |
| [Microsoft.Extensions.FileProviders.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | ファイル参照の抽象化 |
| [Microsoft.Extensions.Hosting.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Hosting.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | ホストの抽象化 |
| [Microsoft.Extensions.Logging.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | ログの抽象化 |
| [Microsoft.Extensions.Options](https://www.nuget.org/packages/Microsoft.Extensions.Options/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | オプションの管理 |
| [Microsoft.Extensions.Primitives](https://www.nuget.org/packages/Microsoft.Extensions.Primitives/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | 変更通知などの共通型 |
| [Microsoft.Identity.Client.Extensions.Msal](https://www.nuget.org/packages/Microsoft.Identity.Client.Extensions.Msal/4.83.1) | 4.83.1 | 製品 | 推移 | MIT | 認証キャッシュの連携 |
| [Microsoft.Identity.Client](https://www.nuget.org/packages/Microsoft.Identity.Client/4.83.1) | 4.83.1 | 製品 | 推移 | MIT | Microsoft ID プラットフォーム認証 |
| [Microsoft.IdentityModel.Abstractions](https://www.nuget.org/packages/Microsoft.IdentityModel.Abstractions/8.14.0) | 8.14.0 | 製品 | 推移 | MIT | 認証ライブラリの共通インターフェイス |
| [Microsoft.Testing.Extensions.Telemetry](https://www.nuget.org/packages/Microsoft.Testing.Extensions.Telemetry/2.5.3) | 2.5.3 | テスト専用 | 推移 | MIT | テスト基盤のテレメトリ拡張 |
| [Microsoft.Testing.Extensions.TrxReport.Abstractions](https://www.nuget.org/packages/Microsoft.Testing.Extensions.TrxReport.Abstractions/2.5.3) | 2.5.3 | テスト専用 | 推移 | MIT | TRX レポート用の型 |
| [Microsoft.Testing.Platform.MSBuild](https://www.nuget.org/packages/Microsoft.Testing.Platform.MSBuild/2.5.3) | 2.5.3 | テスト専用 | 推移 | MIT | テスト実行基盤と MSBuild の連携 |
| [Microsoft.Testing.Platform](https://www.nuget.org/packages/Microsoft.Testing.Platform/2.5.3) | 2.5.3 | テスト専用 | 推移 | MIT | テスト実行基盤 |
| [Microsoft.Win32.Registry](https://www.nuget.org/packages/Microsoft.Win32.Registry/5.0.0) | 5.0.0 | テスト専用 | 推移 | MIT | Windows レジストリ API |
| [RBush.Signed](https://www.nuget.org/packages/RBush.Signed/4.0.0) | 4.0.0 | 製品 | 推移 | MIT | セル範囲の空間索引 |
| [SixLabors.Fonts](https://www.nuget.org/packages/SixLabors.Fonts/1.0.0) | 1.0.0 | 製品 | 推移 | Apache-2.0 | フォントの読み込みと文字の計測 |
| [System.ClientModel](https://www.nuget.org/packages/System.ClientModel/1.10.0) | 1.10.0 | 製品 | 推移 | MIT | クライアントの共通基盤 |
| [System.CommandLine](https://www.nuget.org/packages/System.CommandLine/3.0.1) | 3.0.1 | 製品 | 直接 | MIT | CLI の引数解析 |
| [System.IO.Packaging](https://www.nuget.org/packages/System.IO.Packaging/8.0.1) | 8.0.1 | 製品 | 推移 | MIT | Office Open XML パッケージの処理 |
| [System.Memory.Data](https://www.nuget.org/packages/System.Memory.Data/10.0.3) | 10.0.3 | 製品 | 推移 | MIT | バイナリデータ型 |
| [System.Security.AccessControl](https://www.nuget.org/packages/System.Security.AccessControl/6.0.1) | 6.0.1 | テスト専用 | 推移 | MIT | アクセス制御用の型 |
| [System.Security.Cryptography.ProtectedData](https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/4.5.0) | 4.5.0 | 製品 | 推移 | MIT | 認証キャッシュのデータ保護 |
| [YamlDotNet](https://www.nuget.org/packages/YamlDotNet/18.1.1) | 18.1.1 | 製品 | 直接 | MIT | YAML のイベント解析 |
| [xunit.analyzers](https://www.nuget.org/packages/xunit.analyzers/2.4.0) | 2.4.0 | テスト専用 | 推移 | Apache-2.0 | テストコードの静的解析 |
| [xunit.v3.assert](https://www.nuget.org/packages/xunit.v3.assert/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | アサーション |
| [xunit.v3.common](https://www.nuget.org/packages/xunit.v3.common/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | テストとランナーの共通型 |
| [xunit.v3.core.mtp-v2](https://www.nuget.org/packages/xunit.v3.core.mtp-v2/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | Microsoft.Testing.Platform v2 との連携 |
| [xunit.v3.extensibility.core](https://www.nuget.org/packages/xunit.v3.extensibility.core/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | テスト検出と実行の拡張 API |
| [xunit.v3.mtp-v2](https://www.nuget.org/packages/xunit.v3.mtp-v2/4.0.4) | 4.0.4 | テスト専用 | 直接 | Apache-2.0 | xUnit v3 テストフレームワーク |
| [xunit.v3.runner.common](https://www.nuget.org/packages/xunit.v3.runner.common/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | テストランナーの共通処理 |
| [xunit.v3.runner.inproc.console](https://www.nuget.org/packages/xunit.v3.runner.inproc.console/4.0.4) | 4.0.4 | テスト専用 | 推移 | Apache-2.0 | プロセス内コンソールランナー |
<!-- nuget:end -->

## 更新と検証

[配布候補の生成](../scripts/New-Distribution.ps1)でも、Tool 内の依存マニフェストと各 RID のビルドが出力した `.deps.json` にある NuGet 依存を版ごとに照合する。「製品」の行と第三者告知に一致しない依存があれば生成を停止する。テスト専用の行だけでは配布を許可しない。ランタイムパックは別途 [配布手順](distribution.md) で検査する。

Azure.Identity 1.21.0 の推移依存に含まれる System.Security.Cryptography.ProtectedData 4.5.0 は、旧形式の nuspec にライセンス URL が記載されている。この版は同梱の LICENSE.TXT（MIT）と THIRD-PARTY-NOTICES.TXT を確認し、両ファイルの SHA-256 が一致する場合のみ台帳に反映する。別の版への変更時は再確認する。

追加・更新・削除のたびに、リポジトリのルートで次の手順を実施する。依存管理用スクリプトには PowerShell 7 を使う。

1. `dotnet restore` の後、`dotnet package list --include-transitive --no-restore` で依存の変化を確認する。
2. 変更された各版の NuGet 配布物にある `.nuspec`、ライセンス、追加告知を確認する。必要に応じて同じ版の公式ソースも照合し、下記の手動管理部分を更新する。
3. `pwsh -File scripts/Sync-DependencyDocs.ps1 -Write` で両文書の表を更新し、差分を確認する。
4. CI と同じ `pwsh -File scripts/Sync-DependencyDocs.ps1` で照合する。エラーの場合は未確認のパッケージ、利用条件の変更、表の差分を解消する。

スクリプトは `nuget:begin` と `nuget:end` の間を生成する。用途と告知先はスクリプトの `$reviewed`、著作権表示・条文・追加告知は第三者告知の各節で管理する。ライセンス式が同じでも著作権表示が変わる場合がある。自動照合に加えて、変更版の原文を必ず確認する。

[更新スキル](../.agents/skills/update-nuget-notices/SKILL.md) · [依存選定の経緯](adr/0002-validation.md) · [配布時の注意](adr/0003-license.md)
