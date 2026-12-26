# 配布候補の生成と公開判定

[Issue #8](https://github.com/yomacky95/infra-spec-kit/issues/8)・[#9](https://github.com/yomacky95/infra-spec-kit/issues/9)・[#10](https://github.com/yomacky95/infra-spec-kit/issues/10) の手順。成果物の生成と一般公開は別の操作とする。[タグからの配布](tag-release.md)は確認済みの CI 成果物を使う。リポジトリの公開範囲や設定は変更しない。

## ローカルで再現する

コミット済みのクリーンなチェックアウト、.NET 10 SDK、PowerShell 7.4 以降、Git を使う。配布検査と旧版比較で [PowerShell 7.4 からの Test-Json](https://learn.microsoft.com/powershell/scripting/whats-new/what-s-new-in-powershell-74) を使ってスキーマを検証する。最初の復元と RID ごとのランタイムパック取得には通信が必要。対象ディレクトリは新規にする。検証用ファイルと中間出力は Git 管理外に置く。

```powershell
dotnet restore
pwsh -File scripts/Sync-DependencyDocs.ps1
dotnet package list --vulnerable --include-transitive --no-restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
dotnet format --verify-no-changes --no-restore
pwsh -File scripts/New-Distribution.ps1
pwsh -File scripts/Test-Release.ps1 -Candidates artifacts/candidates
pwsh -File scripts/Test-Distribution.ps1 -Mode Tool
```

[生成スクリプト](../scripts/New-Distribution.ps1)は Directory.Build.props の版を SDK から取得する。既定の出力先は `artifacts/candidates`。変更する場合は生成時に `-OutputDirectory`、検査時に `-Candidates` で同じフォルダーを指定する。

| ファイル | 内容 |
| --- | --- |
| infraspeckit.1.9.0.nupkg | .NET Tool。CLI、依存 DLL、README、MIT ライセンス、第三者告知 |
| `infraspeckit-1.9.0-<RID>.zip` | 自己完結型実行ファイル、README、本体と依存のライセンス・告知、同梱ランタイム固有のライセンス・告知 |
| manifest.json | 版、Git コミット、SDK、RID ごとのランタイム版 |
| SHA256SUMS | 上記各ファイルの SHA-256。配布元の真正性は別途確認する |

Linux では候補フォルダー内で `sha256sum -c SHA256SUMS`、macOS では `shasum -a 256 -c SHA256SUMS`、PowerShell では `Get-FileHash -Algorithm SHA256 ファイル名` で照合できる。[検査スクリプト](../scripts/Test-Distribution.ps1)は全モードでマニフェストと候補のハッシュを照合してから実行する。

## 注文受付の帳票を試す

1.9.0 の [同梱 README](../packaging/README.md#注文受付の設定に表示名を付ける) に、`init` からひな形の編集、表示名の確認、Excel と HTML の出力、テスト報告書での不一致の確認、再テストでの解消の確認、保存 JSON からの判定の再現、3回の履歴、設計差分の確認と Markdown 要約の作成までの手順がある。0.2.0 は `catalog` とカタログ形式 1.1 に未対応。配布形式ごとに別の空の作業ディレクトリで試す。

- .NET Tool は検証用の nupkg を置いた場所で `dnx infraspeckit@1.9.0 --source . --` に続けて各コマンドを実行する。
- 単体版は展開したディレクトリで `.\infraspeckit.exe` または `./infraspeckit` を使う。
- 比較用の [Storage Account](../samples/storage.yaml) と [カタログ 1.0](../samples/catalogs/storage.catalog.yaml) は同じ作業ディレクトリにコピーする。すべてローカルで完結し、Azure には接続しない。

| 設計 | 表示名の不足 | API 未登録 | 帳票で確認する項目 |
| --- | --- | --- | --- |
| 注文受付 | ひな形で2件、編集後0件 | 2件のまま | 外部からのアクセス → 許可しない |
| Storage Account | 0件 | 7件中4件 | 配置リージョン → 東日本 |

## 検査モード

1.4.0 以降の[配布検査](../scripts/Test-Distribution.ps1)では [Storage と架空型の演習](review.md#比較-html-に項目名を添える)を各形式で実行する。カタログの有無で比較 JSON と終了コードが一致することを確認し、[専用スキーマ](../schemas/result-comparison.schema.json)、HTML の分類とパス、部分定義、機密指定、指定版なしのエラーを検査する。両形式の比較 JSON も直接照合する。通常の CI は候補だけで証跡を作る。1.3.0 の証跡との照合は別途行う。

1.1.0 で追加した [`catalog plan`](cli-reference.md#表示カタログの編集箇所を確認する) は各モードの共通検査で確認する。架空型のひな形に対する追加・修正・要確認、Storage の編集不要、カタログ版の選択エラーについて、終了コードと標準出力・標準エラーを検査する。旧版の比較には含めない。

1.5.0 以降は、3種類の導入先で[版番号と機能説明](../scripts/Test-SkillDistribution.ps1)を確認する。[配布検査](../scripts/Test-Distribution.ps1)では上記の編集案と編集後の架空型について、JSON のスキーマ、機密情報の非表示、終了 0・1・2 を検査する。`-CompareTool` では4例の JSON を単体版と Tool で照合する。

続けて [編集前後の検査](../scripts/Test-CatalogEditDistribution.ps1) で、一時プロジェクトに導入した Skill のサンプルを使って[チュートリアルの発展編](tutorial.md#発展編-既存のカタログを手直しする)を再現する。次の条件が揃うことを確認する。

- 架空型では `featureEnabled` と `retryCount` だけが追加候補になり、編集後は不足 0/3。両方の厳密検証で同じ2パスが未登録。Storage では表示名の不足 0/7 に対して API 未登録4件。
- 同じ保存 JSON で3件合格し、表示名だけを編集した前後で判定 JSON とエビデンスが一致する。入力ファイルの SHA-256 も実行前後で変わらない。
- Excel と HTML の設計書で3件の日本語名と値、テスト報告書で同じ名前と元のパスを照合する。セルと HTML の内容を検査するため、印刷や画面上のレイアウトは別途確認する。

- Tool は一時ホームと専用パッケージキャッシュで [dnx](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-exec) と [グローバルインストール](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-install)を試す。SDK が複数ある環境でも global.json の選択を使えるよう `dotnet dnx` を用いる。版は固定し、`--source` でローカルフィードだけを指定する。
- Native は対象 OS・CPU 上で ZIP から取り出した実行ファイルを直接実行する。例は `pwsh -File scripts/Test-Distribution.ps1 -Mode Native -Rid win-x64`。
- Container は対象 CPU の Ubuntu 24.04 ホストで Docker と [runtime-deps](https://github.com/dotnet/dotnet-docker/blob/main/README.runtime-deps.md) の `10.0-noble` を使う。例は `pwsh -File scripts/Test-Distribution.ps1 -Mode Container -Rid linux-x64 -CompareTool`。Arm64 では `linux-arm64` を指定する。イメージ取得後、各コンテナーのネットワークは無効にする。
- 展開時だけ候補フォルダーとホストの `/usr/bin/unzip` を[読み取り専用でマウント](https://docs.docker.com/engine/storage/bind-mounts/)する。コンテナー内で OS、CPU、glibc を検査し、対象 ZIP を `SHA256SUMS` と再照合してから展開する。展開時と CLI の各実行時に `dotnet` コマンドと標準の導入先がないことを確認する。ホストで同梱文書を照合し、取り出した実行ファイルだけを別の場所から同じイメージで起動する。

CI では6環境すべてで Native または Container に `-CompareTool` を追加する。単体版を検査した後にホスト側の .NET 10 SDK の RID を照合し、同じ候補の nupkg を一時ホームに導入する。単体版だけを調べるときはこのオプションを省ける。Linux の単体版は引き続き .NET 未導入のコンテナーで実行する。

```powershell
pwsh -File scripts/Test-Distribution.ps1 -Mode Native -Rid win-x64 -CompareTool
```

両形式で共通の検査を行い、さらに初期例の合格・不一致、架空型、Storage、複数対象、不正な保存データの計6件で終了コードと判定 JSON 全体を直接照合する。複数対象とキー付き配列の設計差分・テストのエビデンス4件も一致を求める。Tool モードでは `dnx` とインストール版を同じ方法で照合する。各実行で Codex、Claude、Copilot の Skill 導入先、同梱サンプル、編集済みファイルの上書き拒否を検査する。

すべての形式で、ソースツリー外から正常な設計、不正な型、存在しないファイルを指定し、終了コード 0・1・2 と JSON を同じ期待値で比較する。外部カタログ併用の変更履歴サンプルを生成して Excel のシートを読み戻す。カタログなしの架空のリソースでも HTML 設計書とテスト仕様書を生成し、文書種別と同じ設定パスの出力を検査する。

各配布形式で `init` を実行し、生成した設計と保存 JSON だけで検証、HTML 出力、構成テストの合格を確認する。その他のオフライン構成テストでは、匿名の保存 JSON を使って合格、差異と除外、入力破損の3通りの終了コード・判定・理由を確認する。設計差分だけの出力と、テスト時の HTML 報告書とエビデンス JSON にも同じ配布検査を適用する。Azure 実測モードは、不正な対応ファイルを認証前に拒否することを配布版で検査する。Azure CLI は実測時に別途必要で、配布物に含めない。

1.3.0 からは[前回と今回の証跡](review.md#前回と今回のテスト結果を比較する)を照合する。新規・継続・解消・比較不能が各1件、継続合格5件で終了 1 となり、HTML で追加確認を追えること、比較結果の JSON が各形式で一致することを確認する。

0.5.0 からは[複数対象のテスト報告書](review.md#設計項目名で確認する)をカタログの有無で2回生成し、どちらも終了 1 でエビデンスがバイト単位で一致することを検査する。表示名を付けた HTML では、設定の相違と追加確認の失敗、リソース全体の除外を追えることと、設計値や値の別名が含まれないことを確認する。

0.4.0 からは各モードで同じ[事前検査](../scripts/Test-PreflightDistribution.ps1)を行う。Azure の認証情報は不要。入力は匿名サンプルと一時コピーに限定し、実測は行わない。テキストと JSON で終了コード、未実測の表示、標準出力と標準エラーへの識別子や値の漏れを検査する。JSON は[スキーマ](../schemas/preflight.schema.json)と照合し、診断位置、式の件数と `testExecuted: false` も確認する。

| 入力 | 期待する結果 |
| --- | --- |
| Storage の設計のみ、または[ダミーの Azure 対応表](../samples/offline/storage.bindings.json)付き | 0・ready。Azure では存在・権限・GET 応答の安全性が未確認 |
| 未対応の式、API 版違い、保存 JSON に未知の ID | 1・invalid。入力内容を出さずに理由を示す |
| 意図的な除外、またはファイル欠落 | 除外は 1・incomplete、読込失敗は 2・error |
| 架空型の容量を 0 から 42、Storage の HTTPS 限定を true から false にした保存 JSON | どちらも 0・ready。同じ入力で `test --snapshot` は 1・FAIL、変更パスに限り `valueMismatch` |

0.3.1 からは [`skill install`](cli-reference.md#プロジェクトに-skill-を導入する) で Codex、Claude Code、GitHub Copilot の各導入先に Skill と参照資料を展開する。Codex 専用のメタデータの有無と、同梱のストレージ設計と保存 JSON でテストが合格することを確認する。各導入先で SKILL.md を編集した後、再導入が終了 2 で拒否され、編集内容が残ることも確認する。

1.2.0 からは、各形式で `targets.yaml` と Storage のカタログから Excel を生成する。ブックの印刷範囲を読み、同じシートに2つの範囲があり、それぞれの先頭行に `storage-app` と `storage-logs` があることを確かめる。[実際の印刷確認](workflow-acceptance.md#120-向けの印刷確認)は別途行う。

0.3.0 からは [`catalog scaffold`](cli-reference.md#表示カタログのひな形を生成する) の出力に同梱 README の YAML 例を反映し、[`catalog coverage`](cli-reference.md#表示名の不足を確認する) の不足2件・終了1から不足0件・終了0への変化を確認する。注文受付と Storage Account の両方で、API 未登録件数と Excel・HTML の表示名と値の組み合わせを照合する。さらに架空の機密項目を加え、ひな形・不足一覧・帳票出力時の診断・帳票に子キーと値が出ないことを確認する。

0.2.0 からは、全形式で実行ファイルの版とコミットをマニフェストに照合し、`init` の再実行拒否と不一致も確認する。配送先の例は並べ替えで6件合格、キー重複で終了2、容量変更で設計差分1件。`diff` と `test --baseline` の設計記録、Excel・HTML 設計書とテスト仕様書の照合規則、実値の非表示を確認する。

`Test-Release.ps1 -Candidates` はタグを作成せず、現在のコミットと候補の版、8ファイルの SHA-256、該当する変更履歴から生成したリリースノートを表示する。PR では CI の `candidates` ログでも確認できる。タグへのリンクはタグ作成後に有効になる。GitHub 側の成果物 ID と外側の ZIP の照合は、マージ後の [Release のプレビュー](tag-release.md)で行う。

## 公開版との互換性

所有者が [比較スクリプト](../scripts/Compare-Distribution.ps1) を .NET Tool と単体版で実行する。通常の CI は旧版を取得しない。Git に `v0.2.0`、`v0.3.1`、`v0.4.0`、`v0.5.0`、`v0.6.0`、`v1.0.0` のタグを用意し、旧版は NuGet.org の署名または GitHub Releases の ZIP の SHA-256 を、候補版はマニフェストと SHA-256 を確認する。各版を別の場所に展開する。版番号が同じ場合もあるので Tool のパッケージキャッシュを分ける。

Windows x64 では次の順で準備する。各検査には新しいディレクトリを使う。

1. `pwsh -File scripts/New-Distribution.ps1` で候補を作り、`pwsh -File scripts/Test-Release.ps1 -Candidates artifacts/candidates` で HEAD とチェックサムを確認する。
2. 検証済みの旧版 nupkg を版ごとの `artifacts/<版>` に置く。旧版の ZIP は `artifacts/native-<版>`、候補の ZIP は `artifacts/native-candidates` に展開する。候補の nupkg は生成先の `artifacts/candidates` に残す。
3. 以下を実行する。候補の版番号が公開版と同じ場合も、`--version` が返すコミットで区別する。

```powershell
$baselines = '0.2.0','0.3.1','0.4.0','0.5.0','0.6.0','1.0.0'
$saved = $env:NUGET_PACKAGES
try {
    foreach ($dir in ($baselines + 'candidates')) {
        $env:NUGET_PACKAGES = "$PWD/artifacts/cache-$dir"
        $version = if ($dir -eq 'candidates') { (Get-Content artifacts/candidates/manifest.json -Raw | ConvertFrom-Json).version } else { $dir }
        dotnet tool install infraspeckit --version $version --tool-path "artifacts/tool-$dir" --source "artifacts/$dir"
        if ($LASTEXITCODE) { throw "Install failed for $dir" }
    }
} finally { $env:NUGET_PACKAGES = $saved }
foreach ($form in 'tool','native') {
    foreach ($version in $baselines) {
        pwsh -File scripts/Compare-Distribution.ps1 -PublishedVersion $version -Published "artifacts/$form-$version/infraspeckit.exe" -Candidate "artifacts/$form-candidates/infraspeckit.exe"
        if ($LASTEXITCODE) { throw "Check $form against $version" }
    }
}
```

旧版の識別情報はタグ、候補版は Directory.Build.props の版と HEAD に一致しなければ停止する。旧タグの設計・カタログ・保存 JSON をソースツリー外で両版に渡す。部分検証、厳密検証、組織ルール違反、キー照合、不正入力を含む14ケースで終了コード、診断、判定、設計差分を含むエビデンスを照合し、双方の JSON を両版のスキーマで検証する。

- 0.2.0（指定省略時）は従来の JSON 一致に加え、Storage と配送先配列の Excel のシート名・セル位置・値、HTML 設計書・テスト仕様書の本文全体を比較する。
- 0.3.1 は診断の説明文と提案を除く JSON の構造と値を比較する。ひな形の表示名不足2件、編集済みの不足0件、表示専用カタログで API 未登録2件の計17ケース。さらに Excel・HTML の表示名と値、3種類の Skill 導入先と上書き保護を確認する。Skill の文面や ZIP 全体の一致は求めない。
- 0.4.0 は上記17ケースに、設計だけの事前検査、未対応の式、保存 JSON の正常・除外・読込失敗、ダミーの Azure 対応表の正常・不正を加えた24ケース。実測は行わない。
- 0.5.0 は上記24ケースに、版指定したカタログでの `test --report` を加えた25ケース。表示名、パス、追加確認、除外対象と要件 ID を確認し、表示の有無でエビデンスが変わらないことも調べる。
- 0.6.0 は上記25ケースに `diff change-history.yaml targets.yaml --evidence <出力先>` を加えた26ケース。差分8件で終了 0、`source` が `design`、`result` が null であることを確認する。`test --baseline` は保存 JSON の不一致を含み終了 1。両者の `design` 全体を[同じ検査](../scripts/Test-DesignDiffDistribution.ps1)で照合する。単独の diff は標準出力の文言を固定せず、エビデンスを新旧スキーマで検証して両版の内容を比較する。
- 1.0.0 は26ケースに架空型の5ケースを加えた31ケース。部分カタログの不足1件、型未登録と API 版違いの不足各2件は終了 1。不正なカタログは終了 2 でグループを返さず、`ISK201` と `ISK202` を返す。部分カタログの `validate --strict` は未登録1件で終了 1。版違いは旧タグのカタログのコピーで API 版だけを変更して作る。

全6版で各形式137ケース、合計274ケース。差異があれば直前のログの引数と旧タグのサンプルで再現し、旧版と候補版の終了コード、診断コード、判定理由、スキーマ検査結果を記録する。互換性を壊す差分があれば公開を保留し、修正するか、利用者が移行できるよう変更前後の入力・コマンドと期待結果を変更履歴に載せる。未検査の独自データについては同じ手順で匿名化した代表例を確認する。

### 1.0.0 との比較範囲

[初回検査](development-status.md#2026-12-21--公開版-100-との互換性比較)では Windows x64 で公開版 `8aacb9c` と候補 `7fa3d97` の両形式各31件が一致した。ARM GET と他 OS の旧版比較は含まない。

| [既存操作](compatibility.md) | 公開版と候補版で確認する内容 |
| --- | --- |
| `catalog coverage`、`validate` | 完全・不足・エラー、型と版の照合、パス、厳密検証、診断コードと位置。説明文と提案だけを診断の比較から除く |
| `preflight`、`test`、`diff` | 事前検査、保存 JSON の判定と理由、設計差分、エビデンス。カタログを指定しても判定記録が変わらないこと |
| `skill install`、`catalog scaffold`、`render` | 両版で導入・上書き拒否、ひな形からの不足検出、Excel・HTML の表示名と値を確認。これらの補助検査を31件に重複計上しない |

`init` の生成と上書き拒否、`render --json`、テスト仕様書、候補版固有の操作は[候補の配布検査](../scripts/Test-Distribution.ps1)と個別テストで扱う。全入力の網羅や実環境の ARM GET、帳票のレイアウト一致は31件の比較範囲外。追加機能を旧版に要求しない。

`preflight` の比較は 0.4.0 以降に限る。配布対象コミットが確定したら、その HEAD で候補を再生成し、新しい作業場所で上記の検査を繰り返す。両版のコミット、環境、形式別件数、差異と移行の要否を[開発記録](development-status.md)に残す。非公開の識別子や値は記録しない。

<a id="対応候補と制限"></a>

## 対応環境と制限

[ADR 0006](adr/0006-cli-distribution.md) に従い、1.9.0 の単体版で正式対応するのは **Ubuntu 24.04（[glibc 2.39](https://documentation.ubuntu.com/release-notes/24.04/)）の x64 と Arm64** に限る。下表の照合実績は [1.9.0 のタグ実行](https://github.com/yomacky95/infra-spec-kit/actions/runs/51903852097)（`e4e0de6`）。Tool は全行で対象 CPU の .NET 10 SDK を使い、同じ候補の単体版と比較した。Linux の単体版だけは実行環境をコンテナーに分けた。

| RID | OS・CPU と実行環境 | Tool と単体版 | .NET 未導入での実行 | 単体版の配布用署名・公証 | 1.9.0 単体版の対応範囲 |
| --- | --- | --- | --- | --- | --- |
| linux-x64 | Ubuntu 24.04 x64 コンテナー | 一致 | 確認 | 署名なし | 正式対応 |
| linux-arm64 | Ubuntu 24.04 Arm64 コンテナー | 一致 | 確認 | 署名なし | 正式対応 |
| win-x64 | Windows Server 2025 x64 | 一致 | 未確認 | Authenticode なし | 参考配布 |
| win-arm64 | Windows 11 Arm64 | 一致 | 未確認 | Authenticode なし | 参考配布 |
| osx-x64 | macOS 15 Intel | 一致 | 未確認 | Developer ID 署名・公証なし | 参考配布 |
| osx-arm64 | macOS 15 Apple Silicon | 一致 | 未確認 | Developer ID 署名・公証なし | 参考配布 |

[0.6.0 の Linux 検査](https://github.com/yomacky95/infra-spec-kit/actions/runs/50543652300)では ZIP をホストで展開した。1.0.0 では [#90](https://github.com/yomacky95/infra-spec-kit/issues/90) に基づき照合と展開もコンテナー内で行った。結果は [CI](../.github/workflows/ci.yml) の各 `standalone` ログに候補のコミット、環境、検査モードとともに残す。PR では CI が検査したマージ用コミットとブランチの先頭が異なる場合がある。候補の識別には `manifest.json` の `commit` を使う。

[1.0.0 の公開判断](https://github.com/yomacky95/infra-spec-kit/issues/92)では配布対象コミットで全6環境の照合を再実行した。正式対応には、その OS・CPU の .NET 未導入環境で ZIP の SHA-256 照合、展開、起動、設計検証、Excel・HTML、保存 JSON、異常系、Skill の上書き拒否まで成功した記録が必要。未確認の環境は正式対応に含めない。参考配布でも、CI で不一致や失敗があれば公開を止める。

Windows と macOS は SDK のあるホストでの実行に限る。両 OS では .NET 10 SDK があれば Tool 版を推奨する。他の Linux ディストリビューションや glibc の他の版には今回の結果を適用しない。

[単一ファイル](https://learn.microsoft.com/dotnet/core/deploying/single-file/overview)にはネイティブライブラリも含める。OS のシステム依存は残る。Linux は glibc 系で、ICU、OpenSSL、zlib などの[必要な OS パッケージ](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install)を確認する。Alpine 用の musl 版は含まない。実行時に Windows では %TEMP%/.net、Linux・macOS では $HOME/.net に展開する。必要なら `DOTNET_BUNDLE_EXTRACT_BASE_DIR` に他者が書き込めないユーザー専用ディレクトリを指定する。

[ランタイムの更新](https://learn.microsoft.com/dotnet/core/deploying/#self-contained-deployment)時は .NET 10 SDK を更新し、対象の全 RID を再生成する。実際に同梱された runtimeconfig の版と該当パックの nuspec・LICENSE・THIRD-PARTY-NOTICES を照合し、manifest の版が修正済みであることを確認する。新しい版の案内と利用例を更新し、テストと SHA-256 の検査を繰り返す。

## 署名と公証の方針

1.0 では Windows の [Authenticode](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/authenticode) と macOS の [Developer ID 署名・公証](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution) を採用しない。発行者証明書や鍵の管理、署名・公証後の配布物の検証手順が未整備のため。Linux でも実行ファイルへの配布用署名は行わない。OS や組織のポリシーで実行が止まったら保護機能を維持する。

- [NuGet.org のリポジトリ署名](https://learn.microsoft.com/en-us/nuget/reference/signed-packages-reference) は NuGet.org で配布される nupkg が対象。GitHub Releases の ZIP や単体実行ファイルには適用されない。
- `SHA256SUMS` は ZIP などの配布物と記載されたハッシュの一致を確認する。同じ場所から入手した一覧だけで発行者の身元は検証できない。配布元と対象タグも確認する。
- 将来導入する場合は鍵の管理と署名・公証工程を別途設計する。署名・公証を反映した最終成果物でハッシュ生成、配布検査、承認を行い、検証済みのバイナリを後から差し替えない。

## 公開前の確認

1. [CI](../.github/workflows/ci.yml) は配布スクリプト、製品プロジェクト設定、共通 props、配布 README、ライセンス、依存台帳、第三者告知、ワークフローに変更がある PR、手動実行またはリリースからの呼び出しで、通常の検査が成功した後に候補を生成する。検証用 artifact はタグ実行で7日間、それ以外は1日間保管する。公開にはタグの実行で検証した成果物を使う。
2. 所有者側で全ブランチとタグを取得し、認証済み gh、Gitleaks 8.30.1 と PowerShell 7 で下記を実行する。GitHub の読み取り権限を要するため、フォークや PR のコードにトークンを渡す CI ジョブにはしない。
3. [検査スクリプト](../scripts/Test-Disclosure.ps1) は浅い履歴を拒否し、取得済みの全参照からたどれるコミット、マージ差分、メッセージ、パス、著者・コミッターのメールを検査する。`-IncludeGitHub` で Issue と PR の本文・コメント・レビューと完了済み Actions ログ、`-Candidates` で指定した配布物を検査する。GitHub の成果物や添付ファイルを自動取得する機能はない。期限切れログ、過去の添付ファイル、バイナリ内部、検査パターン外の個人情報・ホスト名は別途点検する。失効して読めない資料を検証済みと扱わない。
4. [SECURITY.md](../SECURITY.md) の非公開連絡経路、配布先とパッケージ名の所有権、署名、同梱物と再現手順を確認する。公開範囲変更、NuGet.org 送信、GitHub Releases 作成はそれぞれ所有者の明示承認を得る。

```powershell
git fetch origin --tags '+refs/heads/*:refs/remotes/origin/*'
dotnet restore -p:NuGetAuditMode=all
pwsh -File scripts/Sync-DependencyDocs.ps1
dotnet package list --vulnerable --include-transitive --no-restore
pwsh -File scripts/Read-Distribution.ps1 -Candidates artifacts/candidates
pwsh -File scripts/Test-Disclosure.ps1 -Candidates artifacts/candidates -IncludeGitHub
```

各コマンドの成功を確認してから次に進む。[NuGet の監査](https://learn.microsoft.com/nuget/concepts/auditing-packages)では照会失敗や警告を指摘ゼロに数えない。候補は対象の CI 実行から空のディレクトリに取得し、チェックサム検査に加えて `manifest.json` の commit と配布対象 SHA の一致を確認する。

| 点検対象 | 照合方法 |
| --- | --- |
| Tool と単体版全種 | アーカイブ内の `README.md`、`LICENSE`、`THIRD-PARTY-NOTICES.md` を対象 SHA の配布用 README と原文に照合する。Tool は nuspec の MIT・コミットと runtimeconfig のフレームワーク参照を確認する。 |
| 単体版の .NET | RID ごとに manifest の版と [.NET 10 の修正情報](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) を照合する。対応する `Microsoft.NETCore.App.Runtime.<RID>` の nuspec で ID・版・MIT を確認し、`LICENSE.TXT` と `THIRD-PARTY-NOTICES.TXT` の SHA-256 を ZIP 内の各 `DOTNET-*.txt` と比較する。 |
| 非開示と報告経路 | GitHub の非公開報告の有効状態と [報告先](../SECURITY.md)、未解決の Dependabot・Secret scanning の通知を確認する。候補の自動検査はアーカイブの深さ3まで。添付、バイナリ、個人情報など別途点検した範囲と未確認箇所を分けて残す。 |

検査日、対象 SHA、CI 実行、版、結果と未確認事項を記録する。機密情報の露出、未解決の重大な問題、配布条件の不明な同梱物があれば公開を保留する。機密値や脆弱性の詳細は非公開で扱う。修正時は対象 SHA で再検査し、公開済みの場合は修正版を別の版として配布する。
