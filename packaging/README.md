# InfraSpecKit

設計 YAML をローカルで検証し、Excel パラメーターシート、HTML 設計書とテスト仕様書を生成します。構成テストの事前検査と保存済み JSON との比較にも対応します。これらの操作には Excel やクラウドの認証情報は不要です。

[Azure 実測](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/azure-test.md)は `test --azure` でローカル対応ファイルを明示した場合に限ります。この機能には Azure CLI のログインが必要です。実環境の変更は行いません。

## 1.8.0 から更新する場合

設計 YAML、カタログ、保存 JSON、Azure 対応表はそのまま使えます。CLI の版と設計・カタログの形式版は独立しているため、入力ファイルの版を書き換える必要はありません。[1.0.0 から維持する互換性](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/compatibility.md)に、維持する引数、判定規則、JSON と終了コードをまとめています。

- `dnx` で実行する場合は版指定を `infraspeckit@1.9.0` に変更します。
- グローバルツールを更新する場合は `dotnet tool update --global infraspeckit --version 1.9.0` を実行します。
- 単体版はチェックサムを照合して新しいフォルダーに展開します。更新したコマンドに `--version` を付け、表示が `1.9.0+` から始まることを確認します。

手順8では、設計の変更箇所を帳票で確認し、表示名を補い、PR 用の要約を作ります。従来の帳票を作る場合は、これまでと同じ引数を使ってください。

更新の影響を調べるには、同じ設計と保存 JSON で新旧両方の `test --snapshot` を実行し、終了コードと `--format json` の判定・理由を比較します。帳票やエビデンスを保存する場合は、版ごとに出力先を分けてください。[検査した範囲と再現手順](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/distribution.md#公開版との互換性)も参照できます。

## [NuGet.org 版 1.9.0](https://www.nuget.org/packages/infraspeckit/1.9.0)

NuGet.org で所有者 `yomacky95` とバージョンを確認してから、.NET 10 SDK のある環境で実行します。単発で使う場合は次のコマンドを使います。

```sh
dnx infraspeckit@1.9.0 -- --help
```

継続して使う場合はグローバルツールとしてインストールできます。

```sh
dotnet tool install --global infraspeckit --version 1.9.0
infraspeckit --help
```

## AI エージェント用 Skill を導入する

対象プロジェクトのフォルダーで次のコマンドを実行し、Codex、Claude Code、GitHub Copilot のいずれかを選びます。

```sh
dnx infraspeckit@1.9.0 -- skill install
```

自動化する場合は `--agent codex`、`--agent claude`、`--agent copilot` のいずれかを追加します。プロジェクトを開き直して「東日本に Standard ZRS のストレージを1つ。パラシを作って」と依頼できます。既存の同名 Skill は上書きしません。[導入先と使い方](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/cli-reference.md#プロジェクトに-skill-を導入する)も参照してください。

導入済みの場合は空の作業フォルダーに新版を展開し、プロジェクト固有の編集を残して差分を取り込んでください。

## ローカル配布物の実行方法

- .NET Tool 版は .NET 10 SDK を使います。取得した nupkg があるディレクトリで次を実行します。指定したローカルフィードだけを参照します。

```sh
dnx infraspeckit@1.9.0 --source . -- --help
dotnet tool install --global infraspeckit --version 1.9.0 --source .
```

- 単体版は .NET ランタイムを同梱します。正式対応は Ubuntu 24.04（glibc 2.39）の x64・Arm64 です。.NET 未導入のコンテナーで照合・展開から実行まで検査します。Alpine Linux（musl）は対象外です。Windows・macOS の x64・Arm64 は SDK のある環境で検査した参考配布です。両 OS では .NET 10 SDK があれば Tool 版を推奨します。
- OS と CPU に対応する ZIP の SHA-256 を同じリリースの `SHA256SUMS` と照合し、空のフォルダーに展開します。Windows では以下のコマンド名を `.\infraspeckit.exe` に、Linux と macOS では `chmod +x ./infraspeckit` を実行したうえで `./infraspeckit` に読み替えます。OS のライブラリとユーザー専用の書き込み可能な展開先が必要です。
- SHA-256 は ZIP の一致を確認するものです。単体版には配布用のコード署名・公証を施していません。OS が実行を止めた場合は保護機能を維持してください。

## 注文受付の設定に表示名を付ける

架空の注文受付サービスが「同時に10件まで、外部からのアクセスは禁止」という設計どおりかを確認し、同じ設計から Excel と HTML を作ります。クラウド接続やソースコードは不要です。`dnx` の場合は各行の先頭の `infraspeckit` を `dnx infraspeckit@1.9.0 --` に置き換えてください。ローカルの nupkg を使う場合は `dnx infraspeckit@1.9.0 --source . --` にします。

### 1. 設計とひな形を生成する

新規または空の `demo` を使います。生成した設計と保存 JSON の比較は2件とも合格します。

```sh
infraspeckit init --output demo
infraspeckit validate demo/design.yaml
infraspeckit preflight demo/design.yaml --snapshot demo/snapshot.json --format json
infraspeckit test demo/design.yaml --snapshot demo/snapshot.json
infraspeckit catalog scaffold demo/design.yaml --output demo/catalogs
infraspeckit catalog plan demo/design.yaml --catalog demo/catalogs
infraspeckit catalog coverage demo/design.yaml --catalog demo/catalogs
```

`preflight` は `ready` と `testExecuted: false` を返します。設定値を比較するのは次の `test` です。ひな形の表示名は2つともパスのままなので、`plan` は `UPDATE` を2件、`coverage` は `missing 2/2` を示し、どちらも終了コード 1 になります。

設計を変更したときも、既存カタログに対して `catalog plan` を実行します。`ADD` は表示定義の追加、`UPDATE` は既存の日本語名の補完・修正、`REVIEW` は保護対象の確認です。ファイルは書き換えません。型と API 版が一致するカタログがない場合は、指定先と版を確認してください。不足パスだけを調べる場合は `catalog coverage --format json` を使います。

編集種別で処理を分ける場合は、次のコマンドを実行します。

```sh
infraspeckit catalog plan demo/design.yaml --catalog demo/catalogs --format json
```

この例では終了 1、全体の `status` は `incomplete` です。[編集案の JSON](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/schemas/catalog-plan.schema.json) で `groups[0].status` が `matched` であることを確認します。`edits` に並ぶ `/properties/capacity` と `/properties/publicAccess` の `kind` はどちらも `update` です。`add` は新規追加、`review` は人に確認してください。`notFound` や `apiVersionMismatch` のグループでは `edits` が空でも型と版の確認が必要です。

### 2. 日本語名を付けて不足を確認する

`demo/catalogs/001-widgets.catalog.yaml` を開き、先頭の5行を残して `display:` から末尾までを次の内容に置き換え、UTF-8 で `demo/orders.yaml` に別名保存します。設計の値とカタログの `path` は変えません。

```yaml
display:
  - path: "/properties/capacity"
    name: {ja: "同時に受け付ける注文数"}
  - path: "/properties/publicAccess"
    name: {ja: "外部からのアクセス"}
    valueLabels:
      - {value: false, label: "許可しない"}
      - {value: true, label: "許可する"}
```

```sh
infraspeckit catalog plan demo/design.yaml --catalog demo/orders.yaml
infraspeckit catalog coverage demo/design.yaml --catalog demo/orders.yaml
infraspeckit validate demo/design.yaml --catalog demo/orders.yaml --format json
```

`plan` で編集候補がなくなり、`coverage` は `missing 0/2`、`complete` を示します。どちらも終了 0 です。不足があれば、表示されたパスの `name.ja` を確認します。終了 2 は入力エラーなどで判定できなかった場合です。

### 3. 2つの帳票を見比べる

```sh
infraspeckit render demo/design.yaml --catalog demo/orders.yaml --output demo/orders.xlsx
infraspeckit render demo/design.yaml --catalog demo/orders.yaml --format html --output demo/orders.html
```

Excel の `widgets` シートと HTML の `orders-demo` で「同時に受け付ける注文数」が 10、「外部からのアクセス」が「許可しない」と読めれば完了です。生成ファイルは上書きしないため、やり直すときは別の出力名を使ってください。

印刷プレビューでは、設定値と同じページにリソース名 `orders-demo` と論理 ID `orders` があることを確認できます。[複数リソースの例](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/targets.yaml)と [Storage のカタログ](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/catalogs/storage.catalog.yaml)を保存すると、業務データと監査ログを別々のページで確認できます。

```sh
infraspeckit render targets.yaml --catalog storage.catalog.yaml --output targets.xlsx
```

### 4. 不一致を設計書の項目名で確認する

`demo/snapshot.json` を `demo/drift.json` にコピーし、コピーの `"capacity": 10` を `"capacity": 11` に変更します。設計とカタログはそのまま使います。

```sh
infraspeckit test demo/design.yaml --snapshot demo/drift.json --catalog demo/orders.yaml --report demo/review.html --evidence demo/evidence.json
```

合格1件、不一致1件で終了コードは 1 です。`demo/review.html` の「要確認」に「同時に受け付ける注文数」と `/properties/capacity` が表示されます。論理 ID `orders` を選ぶと、判定の詳細で理由コード `valueMismatch` を確認できます。

0.5.0 から `test --report` で設計書と同じカタログを指定できます。表示名がない項目はパスで確認します。表示名の有無で判定やエビデンス JSON は変わりません。複数の版が該当する場合は `--catalog-version` で使用する版を指定します。API 制約や組織ルールは `validate --catalog` で別途検証してください。

### 5. 前回の不一致が解消したか確認する

手順4の `demo/evidence.json` を前回の記録にします。今回は設計どおりの `demo/snapshot.json` でテストし、結果を別のファイルに保存します。

```sh
infraspeckit test demo/design.yaml --snapshot demo/snapshot.json --evidence demo/current.json
infraspeckit compare-results demo/evidence.json demo/current.json --design demo/design.yaml --report demo/comparison.html --catalog demo/orders.yaml
```

どちらも終了 0 です。`demo/comparison.html` の「解消」で「同時に受け付ける注文数」（`/properties/capacity`）が FAIL から PASS に変わり、「継続合格」で「外部からのアクセス」（`/properties/publicAccess`）が両方とも PASS になっていることを確認します。自動処理には `--format json` を使えます。

比較できた通常の設定だけに今回の名前が付きます。未登録の項目、追加確認、比較不能の行はパスや ID で追えます。機密指定した親の下は比較 HTML で親までを示します。カタログが複数版ある場合は `--catalog-version` で選択します。定義の破損や競合、指定版がない場合は結果を作らず終了 2 になります。

前回の設計が異なる場合は `--previous-design` に当時の YAML、`--design` に今回の YAML を指定します。旧設計を省くと両方に今回の設計が使われます。期待値だけを変更した場合でも解消と読めるため、各回の設計と証跡の対応が分からなければ比較を保留してください。[同じ前回から2通りを比べる演習](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/tutorial.md#テストが合格に変わった理由を調べる)で試せます。

Azure 実測の証跡を照合する場合は、各時点の対応表を `--before-bindings` と `--after-bindings` に指定します。比較中の認証や再取得はありません。

既定では対象や期待値の変更、配列の要素、除外や記録の欠落は「比較不能」です。比較 HTML では比較不能の行数と識別できる論理 ID 数を分け、ID から明細に移動できます。新規・継続の不一致や比較不能があれば終了 1、いずれかの実行に ERROR がある場合や入力・出力のエラーは終了 2 です。[複数リソースでの比較例と判定規則](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/review.md#前回と今回のテスト結果を比較する)も参照してください。

### 6. 保存 JSON から判定を再現する（任意）

手順4と5では設計を変えていないので、前回と今回に同じ YAML を指定します。前回は同時に11件、今回は10件の保存データを使います。

```sh
infraspeckit compare-results demo/evidence.json demo/current.json --previous-design demo/design.yaml --design demo/design.yaml --before-snapshot demo/drift.json --after-snapshot demo/snapshot.json --format json
```

前回の不一致も含めて判定が証跡と一致し、手順5と同じ解消1件・継続合格1件で終了 0 になります。試しに前回の `--before-snapshot` にも `demo/snapshot.json` を指定すると、前回の不一致を再現できません。終了 2 で標準エラーに理由を示し、比較 JSON や HTML は生成しません。

[再現検査](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/cli-reference.md#保存-json-から判定を再現する)は保存 JSON によるテスト専用です。Azure 実測の証跡や対応表とは併用できません。別の入力でも同じ判定になることがあるため、ファイルの出所と実行順は[実行時の記録](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/review.md#pr-review)で確認してください。

### 7. 解消した不一致が再発する例を確認する

手順4と5の後、同じ不一致がもう一度発生した状況を再現します。次のテストは不一致1件で終了 1 になります。

```sh
infraspeckit test demo/design.yaml --snapshot demo/drift.json --evidence demo/again.json
```

次の内容を UTF-8 で `demo/runs.json` に保存します。ファイル名は一覧のあるフォルダーを基準に書きます。

```json
{
  "runs": [
    {"design":"design.yaml","evidence":"evidence.json","snapshot":"drift.json"},
    {"design":"design.yaml","evidence":"current.json","snapshot":"snapshot.json"},
    {"design":"design.yaml","evidence":"again.json","snapshot":"drift.json"}
  ]
}
```

```sh
infraspeckit compare-history demo/runs.json --report demo/history.html --markdown demo/summary.md --format json
```

この例では全回の保存 JSON を指定して判定を再現します。履歴は終了 1 です。`demo/history.html` で同じ容量の検査が 1 → 2 で解消、2 → 3 で新規不一致になったことを確認します。初回と最後だけを比較すると、途中の解消を見落とします。除外やエラーをまたいで再発を判断しないでください。

`demo/summary.md` は件数と確認事項だけをまとめます。外部へ投稿する処理はありません。2回比較でも `--markdown` に未使用のファイル名を指定できます。

配列の並べ替えを追う場合は、全回の設計・証跡・保存 JSON を用意し、`--match-array-keys` を追加します。各階層の `arrayMatching` が一致し、同じ要素と確定した設定だけを比較します。[配列と除外を含む4回の例](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/tutorial.md#history)と[実行一覧と出力の仕様](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/cli-reference.md#history)も参照してください。

### 8. 設計変更をレビューする

手順1と2で作った設計とカタログを使います。`demo/design.yaml` を `demo/retry.yaml` にコピーし、コピーの `publicAccess: false` の下に同じ字下げで `retryCount: 3` を追加します。

```sh
infraspeckit render demo/retry.yaml --baseline demo/design.yaml --catalog demo/orders.yaml --output demo/changes.xlsx
infraspeckit render demo/retry.yaml --baseline demo/design.yaml --catalog demo/orders.yaml --format html --output demo/changes.html
infraspeckit render demo/retry.yaml --baseline demo/design.yaml --catalog demo/orders.yaml --format test-spec --output demo/checks.html
infraspeckit diff demo/design.yaml demo/retry.yaml --markdown demo/summary.md --evidence demo/changes.json
```

Excel と HTML の「設計差分」から「設定へ」を開くと、追加した設定の値 3 を確認できます。今回の編集候補は `/properties/retryCount` の ADD 1件です。`demo/orders.yaml` の `display` に次の2行を追記し、出力名を変えて帳票を作り直してください。

```yaml
  - path: "/properties/retryCount"
    name: {ja: "再試行回数"}
```

「再試行回数」が表示され、設計差分は1件のまま、編集候補が0件になります。テスト仕様書は確認対象を示し、構成テストは実行しません。`summary.md` には設定の追加1件が記録されます。PR に転記する前に件数を共有できるか確認してください。[削除や配列の移動の読み方](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/review.md#design-review)も参照できます。

### Storage Account の例との違い

注文受付は表示名だけを定義したため、`validate` の `unregisteredPaths` に2項目が残ります。[Storage Account の設計](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/storage.yaml)と[既存カタログ](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/catalogs/storage.catalog.yaml)をそれぞれ `storage.yaml`、`storage.catalog.yaml` として保存すると、同じ手順を試せます。

```sh
infraspeckit catalog coverage storage.yaml --catalog storage.catalog.yaml
infraspeckit validate storage.yaml --catalog storage.catalog.yaml --format json
infraspeckit render storage.yaml --catalog storage.catalog.yaml --output storage.xlsx
infraspeckit render storage.yaml --catalog storage.catalog.yaml --format html --output storage.html
```

こちらは7項目すべてに表示名があり、API の型定義は3項目です。残り4項目も「配置リージョン」などの名前で読めます。どちらの例も `validate --strict` では API 未登録項目があるため終了 1 になります。

設計とカタログの各形式 1.0 / 1.1 は引き続き利用できます。順序が変わる配列には任意の [照合キー](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/specification-format.md#配列のキー照合) を指定できます。指定しない場合は従来どおり順序も検査します。

## 構成テストの前に入力を点検する

0.4.0 から `preflight` で設計と追加検査の式を確認できます。保存 JSON または Azure 対応表があれば、どちらか一方を指定して対象の対応関係も点検できます。次の例では、上の Storage Account の設計と、[保存 JSON](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/offline/storage.json) と [ダミーの対応表](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/samples/offline/storage.bindings.json) をそれぞれリンク先と同じファイル名で保存します。

```sh
infraspeckit preflight storage.yaml
infraspeckit preflight storage.yaml --snapshot storage.json --format json
infraspeckit preflight storage.yaml --azure storage.bindings.json --format json
```

3つとも終了 0（`ready`）になります。Azure 対応表の点検はログインも通信も行わず、リソースの存在、権限、GET 応答の安全性は未確認です。ダミーの対応表は実測には使わないでください。

終了 1 のときは `invalid`（不備）か `incomplete`（意図的な除外あり）かを確認し、`diagnostics` の `code` と `path` を手掛かりに入力を見直します。終了 2 はファイルの読込失敗などです。[事前検査の詳細](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/cli-reference.md#構成テストの事前検査)も参照してください。

## 最小例

以下を UTF-8 で `design.yaml` に保存します。識別子は架空です。

```yaml
version: "1.0"
metadata: {project: Demo, environment: test}
target: {provider: azure, subscriptionId: example, resourceGroup: rg-demo}
resources:
  - id: store
    name: demo
    type: Microsoft.Storage/storageAccounts
    apiVersion: "2025-08-01"
    expected: {location: japaneast}
```

```sh
infraspeckit validate design.yaml --format json
infraspeckit render design.yaml --output design.xlsx
infraspeckit render design.yaml --format html --output design.html
infraspeckit render design.yaml --format test-spec --output tests.html
```

検証成功は終了コード 0、設計エラーは 1、ファイルや実行上の失敗は 2 です。既存ファイルは上書きしません。外部定義を使う場合は `--catalog <path>` を指定します。マスキングは完全ではありません。秘密の実値を入力しないでください。

上記の例では `{"resources":{"store":{"location":"japaneast"}}}` を UTF-8 の `demo.json` として保存すると、次のコマンドで比較できます。全件合格は終了コード 0、差異や除外は 1、入力不備や評価エラーは 2 です。

```sh
infraspeckit test design.yaml --snapshot demo.json --format json
infraspeckit test design.yaml --snapshot demo.json --report review.html --evidence evidence.json
```

旧版を `before.yaml` として用意すると、`infraspeckit diff before.yaml design.yaml --report diff.html` で設計変更を確認できます。報告書とエビデンスには設定値や応答本文を出力しません。

[プロジェクトと使用例](https://github.com/yomacky95/infra-spec-kit) · [CLI](https://github.com/yomacky95/infra-spec-kit/blob/v1.9.0/docs/cli-reference.md)

本体の MIT ライセンスは LICENSE、依存ライブラリの告知は THIRD-PARTY-NOTICES.md を参照してください。単体版には DOTNET-LICENSE.txt と DOTNET-THIRD-PARTY-NOTICES.txt も同梱します。
