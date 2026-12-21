# 設計からテスト報告書までの受け入れ検査

[Issue #88](https://github.com/yomacky95/infra-spec-kit/issues/88) で [CLI 1.0 の互換性](compatibility.md) に沿って確認した手順。設計書で見つけた項目を、**論理 ID とパス**でテスト仕様書、報告書、エビデンスまで追う。追加確認では確認 ID と式を使う。

## 空の作業場所で始める

リポジトリのルートから PowerShell 7 で実行する。以下は Windows の例。CLI は対象コミットからビルドし、サンプルは同じコミットのコピーを使う。実際の Azure への接続は不要。

```powershell
dotnet build -c Release
$cli = (Resolve-Path src/InfraSpecKit.Cli/bin/Release/net10.0/infraspeckit.exe).Path
$work = New-Item -ItemType Directory -Path "artifacts/review-$(New-Guid)"
Copy-Item -LiteralPath samples,providers -Destination $work -Recurse
Set-Location $work
& $cli --version
```

終了コードは各コマンド直後の `$LASTEXITCODE` で確認する。コード中の行末のコメントは期待値を示す。出力先は再利用しない。

まず[チュートリアル](tutorial.md)の `infraspeckit` を `& $cli` に置き換えて進める。準備で案内する公開版 ZIP の代わりに上のコピーを使う。手順4の `reports/tutorial/confirmed.json` は後でも使う。

- 架空の注文受付は C# の追加もカタログも不要。初回は2件合格。保存データの容量を 10 → 11 → 10 と変えても事前検査は常に終了 0。テストは順に終了 0、1、0。
- 表示カタログのひな形は未設定 2/2 で終了 1。表示名を補うと 0/2 で終了 0。Excel と HTML に「同時に受け付ける注文数」「10」が並ぶ。API 制約の未登録は引き続き2件。
- 架空型の厳密検証は `widgets-strict.yaml` が終了 0、組織ルールに違反する `invalid-policy.yaml` は通常検証で終了 1（`ISK405`）。配列の例は並べ替え後も6件合格。

## Storage の検証範囲を見分ける

```powershell
$s = 'samples/storage.yaml'
$c = 'samples/catalogs/storage.catalog.yaml'
(Get-Content $s -Raw).Replace('2025-08-01','2099-01-01') | Set-Content other.yaml
& $cli validate $s --catalog $c --format json                          # 0
& $cli validate $s --catalog $c --strict --format json                 # 1 ISK406
& $cli validate other.yaml --catalog $c --format json                  # 0 apiVersionMismatch
& $cli validate other.yaml --catalog $c --strict --format json         # 1 ISK408
& $cli validate $s --catalog $c --catalog-version unknown --format json # 1 ISK305
```

一致する版でも `/location`、`/kind`、`/sku/name`、`/properties/minimumTlsVersion` に API 制約がない。部分検証は未登録を報告し、厳密検証は4件とも違反にする。架空の API 版では7項目すべてが未登録になる。カタログ自体の版を明示した場合も別の版に切り替わらない。

## 同じ設計で差分と判定を照合する

単一対象は、旧設計と不一致の保存データをサンプルから作る。複数対象は[レビュー手順](review.md)と同じ新旧の設計を使う。

```powershell
(Get-Content $s -Raw).Replace('TLS1_2','TLS1_0') | Set-Content before.yaml
(Get-Content samples/offline/storage.json -Raw).Replace('TLS1_2','TLS1_0') | Set-Content drift.json
$cases = @(
    @{ id='storage'; design=$s; old='before.yaml'; drift='drift.json'; fixed='samples/offline/storage.json' }
    @{ id='targets'; design='samples/targets.yaml'; old='samples/change-history.yaml'
       drift='samples/offline/targets-drift.json'; fixed='reports/tutorial/confirmed.json' }
)
foreach ($case in $cases) {
    $id = $case.id
    $design = $case.design
    & $cli render $design --catalog samples/catalogs --output "$id.xlsx"                       # 0
    & $cli render $design --catalog samples/catalogs --format html --output "$id.html"          # 0
    & $cli render $design --catalog samples/catalogs --format test-spec --output "$id.spec.html" # 0
    & $cli diff $case.old $design --report "$id-diff.html" --evidence "$id-diff.json"          # 0
    foreach ($state in 'drift','fixed') {
        $snapshot = $case[$state]
        & $cli preflight $design --snapshot $snapshot
        "$id $state preflight = $LASTEXITCODE"
        & $cli test $design --snapshot $snapshot --baseline $case.old --catalog samples/catalogs `
            --report "$id-$state.html" --evidence "$id-$state.json"
        "$id $state test = $LASTEXITCODE"
    }
}
& $cli preflight $s --snapshot samples/invalid.yaml --format json # 1 invalidJson
& $cli test $s --snapshot samples/invalid.yaml --format json      # 2 invalidSnapshot
```

| 設計と保存データ | preflight | test | 判定 |
| --- | --- | --- | --- |
| storage drift | 0 ready | 1 | 合格7、不一致1。最小 TLS バージョンが異なる |
| storage fixed | 0 ready | 0 | 合格8。追加確認 ST-001 を含む |
| targets drift | 1 incomplete | 1 | 合格6、不一致2、除外1 |
| targets fixed | 0 ready | 0 | 合格9。監視リソースも検査済み |

`*-diff.json` の `design` は、同じ設計の修正前後のエビデンスと一致する。単一対象は設定変更1件、複数対象は変更8件。設計差分だけなら `result` は null。保存データを修正して全件合格しても設計差分は残る。

## 報告書の読み合わせ

| どこを見るか | 確認結果 |
| --- | --- |
| 設計差分の `storage-logs` | `/sku` の `removed` は設計から検査項目を削除したことを示す。実環境の削除は判断できない |
| 要確認の `storage-app` | `/properties/allowBlobPublicAccess` は FAIL・`valueMismatch`。設計書の「許可しない」は仕様書では真偽値 `false` |
| 同じリソースの追加確認 | `TAG-001` は `$.tags.Owner` が見つからず FAIL・`notFound` |
| `network-monitor` | リソース全体が SKIP・`excluded`。子項目の合格を補わない |
| 模擬取得での `storage-main` | HTTP 403 で ERROR・`accessDenied` が1件、CLI 終了 2。報告書とエビデンスに要件 SEC-001 が残る |

次の2件は別の端末でリポジトリのルートから実行する。前者は表示名だけを「Blob の匿名アクセス」から「匿名読み取りの許可」に変え、HTML の表示、判定 JSON の一致、エビデンスのバイト一致を検査する。後者は認証と応答を模擬する。どちらもテスト自体は終了 0。

```sh
dotnet test -c Release --no-build --filter "FullyQualifiedName~LabeledReviewLinksEachAlertWithoutChangingResultsOrEvidence|FullyQualifiedName~CollectionFailureIsReportedOnceWithRequirementsAndNoResponseData"
```

## 表示の確認記録

2026-12-20、Windows x64、.NET SDK 10.0.401、[10507d0](https://github.com/yomacky95/infra-spec-kit/commit/10507d09bd4d0b209b7fac24f284066fa04ee0f9) の Release ビルドで上記の結果を確認した。長文は `samples/change-history.yaml` のコピーで版 1.3 の `details` 末尾に番号付きの日本語12行（各約40字）を追記し、同じ方法で Excel と HTML を生成した。

- **Excel 16.0.20625.20232** で読み取り専用で開いた。通常とセルの塗りつぶしを解除した状態を Excel から PDF に出力して目視した。業務データと監査ログは対象名、論理 ID、リソースグループで区別できる。背景色なしでも「Blob の匿名アクセス」「許可しない」「認証なしでの Blob の読み取りを禁止」が同じ行で読めた。変更履歴は「続き」を挟んで12番まで表示され、詳細と一覧を結ぶリンクの参照先も確認した。
- **Microsoft Edge 159.0.4402.55** のオフライン画面（1320 × 810）で通常と背景なしの表示を確認した。設計書から管理対象をたどり、仕様書でパスと型を照合した。報告書の「要確認」から3件それぞれの詳細に移動し、理由コードを確認した。変更履歴は12番と次の版の境目まで読めた。
- この印刷条件では、2つ目のストレージの見出しと設定表が別ページになる。単独のページで対象を特定する場合は前ページも参照する。Excel の対話操作、他のプレビューア、別の画面幅・用紙設定、Azure 実測は今回の確認範囲外。公開判断時は[対象コミットで再確認](roadmap.md#m15--100-の公開条件)する。

## 1.2.0 向けの印刷確認

2026-12-21、Windows x64、.NET SDK 10.0.401、Excel 16.0.20625.20232 で確認した。1.1.0 の [targets.yaml](../samples/targets.yaml) では4ページ目に監査ログの名前と管理対象があり、5ページ目のリソースグループと設定値からは論理 ID を確認できなかった。

同じ条件で試すには `v1.2.0` のソースを展開し、ルートから未使用の出力先を指定する。

```powershell
dotnet build -c Release
dotnet run --project src/InfraSpecKit.Cli -c Release --no-build -- render samples/targets.yaml --catalog samples/catalogs --output reports/targets-print.xlsx
```

Excel でブック全体を印刷範囲に従って PDF に出力する。次に全シートの使用範囲で塗りつぶしを解除して再度出力し、保存せずに閉じる。以下は通常・白地の両方で確認した A4 横の結果。

| 入力と準備 | 確認結果 |
| --- | --- |
| `targets.yaml` と `samples/catalogs` | 全7ページ。4ページ目は業務データの設定4件。5ページ目に監査ログ、`storage-logs`、`rg-monitoring` と設定3件がそろう。太い上罫線でリソースの先頭が分かる |
| `storage.yaml` と同じカタログ | 全3ページ。概要、設定表、API 参照の順で、単一リソースも確認できる |
| `widgets.yaml` のコピーの `expected.properties` に `param01` から `param42` を整数値で追加し、カタログを省略 | 設定44件が3ページに分かれる。各ページでリソース名・論理 ID と列見出しを確認でき、末尾は `param42` |
| `change-history.yaml` のコピーで版 1.3 の `details` 末尾とリソースの `design.rationale` に番号付きの日本語36行（各約40字）を追加し、同じカタログを指定 | 全10ページ。4ページ目に「詳細 1」「版 1.3」の36行目と、次の版の見出し・本文がそろう。9ページ目には監査ログの設計理由の36行目と設定表がある |

ページ番号はこの環境での観測値。別のプリンター、フォントやプレビューアでの一致は保証しない。CI は印刷範囲、リンク先、項目の順序と件数、長文の復元、機密値と数式の不在をブックから検査する。Excel のインストールやクラウド接続は不要。
