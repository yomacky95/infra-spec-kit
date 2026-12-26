# CLI 1.0 の互換性

1.0 系で維持する動作を、現在の [CLI リファレンス](cli-reference.md)と回帰テストに対応付けたものです。[公開判断](roadmap.md#m15--100-の公開条件)の基準として使います。CLI の版を上げても、設計やカタログの形式版は独立して選べます。

## コマンドと終了コード

[引数の一覧](cli-reference.md#cli-リファレンス)にある引数とその組み合わせ、既定値、出力先、終了コードを維持します。次の例では `infraspeckit` を省略し、[samples](../samples) の親から実行します。出力先には新しい名前を使います。

引数の解析や組み合わせのエラーは **終了 2、標準エラーに使い方、標準出力に JSON なし** です。例えば `test samples/storage.yaml --format json` は取得元がありません。一方、`--snapshot missing.json` を追加して、設計は読めても保存 JSON が存在しない場合は終了 2 でも、標準出力に `inputReadFailed` を含む結果 JSON が出ます。ヘルプと版表示はテキストです。

| 操作例 | 既定動作と出力 | 終了コードと検査箇所 |
| --- | --- | --- |
| `init --output demo` | 省略時は現在のディレクトリ。空または新規の場所に design.yaml と snapshot.json を作り、標準出力に次の操作を表示 | 0 成功、2 空でない出力先や書込失敗。[InitTests](../tests/InfraSpecKit.Tests/InitTests.cs) |
| `skill install --agent codex --output demo` | 既定のプロジェクトは現在のディレクトリ。対話時は選択、非対話時はエージェント名が必要。標準出力に導入先を表示 | 0 成功、2 選択失敗や同名 Skill の存在。[SkillInstallTests](../tests/InfraSpecKit.Tests/SkillInstallTests.cs) |
| `catalog scaffold samples/starter.yaml --output draft` | 空または新規のディレクトリに表示カタログを作り、標準出力に件数を表示 | 0 成功、1 不正な設計や変換不可、2 入出力失敗。[CatalogScaffoldTests](../tests/InfraSpecKit.Tests/CatalogScaffoldTests.cs) |
| `catalog coverage samples/starter.yaml --catalog draft` | 日本語名の不足を集計。未編集のひな形では2件不足 | 0 complete、1 incomplete、2 error。[CatalogCoverageTests](../tests/InfraSpecKit.Tests/CatalogCoverageTests.cs) |
| `validate samples/widgets.yaml` | 基本検証。カタログと provider 表示定義は任意 | 0 有効、1 検証違反、2 読込・実行失敗。[CliTests](../tests/InfraSpecKit.Tests/CliTests.cs) |
| `render samples/storage.yaml --output design.xlsx` | 既定は xlsx。html と test-spec は .html に保存。診断は標準出力。管理範囲の実 ID は既定で非表示 | 0 生成成功、1 検証違反、2 入出力・実行失敗。[RenderTests](../tests/InfraSpecKit.Tests/RenderTests.cs) |
| `preflight samples/storage.yaml` | 設計と式を点検。保存 JSON または Azure 対応表の片方を追加可能。認証・通信・値比較は行わない | 0 ready、1 invalid / incomplete、2 error。[PreflightTests](../tests/InfraSpecKit.Tests/PreflightTests.cs)・[ArmPreflightTests](../tests/InfraSpecKit.Tests/ArmPreflightTests.cs) |
| `test samples/storage.yaml --snapshot samples/offline/storage.json` | 取得元は保存 JSON または明示した Azure 対応表の片方が必須。例では8件合格 | 0 全件 PASS、1 FAIL または SKIP、2 ERROR や処理失敗。ERROR を優先。[OfflineTestTests](../tests/InfraSpecKit.Tests/OfflineTestTests.cs) |
| `diff samples/change-history.yaml samples/targets.yaml --evidence changes.json` | 取得せず設計を比較。標準出力に差分件数。例では8件 | 0 差分の有無を問わず生成成功、2 設計不備や入出力失敗。[ReviewTests](../tests/InfraSpecKit.Tests/ReviewTests.cs) |

- `init`、`skill install`、`catalog scaffold`、`diff` の失敗は標準エラーに出ます。残る5操作は既定で標準出力にテキスト、次表の指定で JSON 文書1個を出します。引数エラーは前述の共通規則が優先です。
- 既存の出力を上書きしません。`render` の既存ファイルは `ISK003`、`test` の報告先が既存なら `reportFailed` です。`--report` は .html、`--evidence` は .json です。`diff` と `test --baseline` には少なくとも一方が必要です。両方を指定すると HTML、JSON の順に保存するため、後者で失敗すると HTML が残る場合があります。[出力処理](../src/InfraSpecKit.Cli/Program.cs)・[LocalFilesTests](../tests/InfraSpecKit.Tests/LocalFilesTests.cs)
- `test --report` のカタログは表示名にだけ使います。API 制約や組織ルールは `validate` で確認します。設計差分は `--baseline` からの変更であり、終了コードは新版に対する構成テストの結果で決まります。

## 機械向けの出力

| 指定 | JSON Schema | 維持する意味 |
| --- | --- | --- |
| `validate --format json`、`render --json` | [diagnostics](../schemas/diagnostics.schema.json) | valid、[診断コード](validation-rules.md)、位置、カタログの照合範囲 |
| `catalog coverage --format json` | [catalog-coverage](../schemas/catalog-coverage.schema.json) | 表示名の充足状態、グループ、未登録パスとエラーコード |
| `preflight --format json` | [preflight](../schemas/preflight.schema.json) | 対象範囲、診断、未確認事項、testExecuted は false |
| `test --format json` | [test-result](../schemas/test-result.schema.json) | 総合判定、件数、個々の状態と[理由コード](offline-test.md) |
| `test`、`diff` の `--evidence` ファイル | [evidence](../schemas/evidence.schema.json) | source、設計と[結果の対応](review.md)。diff は source が design、result が null。test は snapshot / azure と上記結果 |

## 入力と判定

| 入力 | 保証する動作と例 | 検査箇所 |
| --- | --- | --- |
| [設計 YAML](../schemas/specification.schema.json) | [1.0](../samples/storage.yaml) は単一の target、[1.1](../samples/targets.yaml) は targets と参照。未知の型も基本検証・出力・保存データ比較が可能。重複キーと未知の構造キーは拒否 | [ValidationTests](../tests/InfraSpecKit.Tests/ValidationTests.cs) |
| [カタログ YAML](../schemas/catalog.schema.json) | 1.0 は properties が必要。1.1 は display だけでも有効。API 制約、表示、組織ルールを分離 | [CatalogTests](../tests/InfraSpecKit.Tests/CatalogTests.cs)・[ResourceValidationTests](../tests/InfraSpecKit.Tests/ResourceValidationTests.cs) |
| [provider 表示 YAML](../schemas/provider.schema.json) | 1.1 の管理範囲の表示名と列順を指定。重複定義は拒否。ID の表示には明示指定が必要 | [ManagementTargetTests](../tests/InfraSpecKit.Tests/ManagementTargetTests.cs) |
| [保存 JSON](../schemas/snapshot.schema.json) | 論理 ID で対応付ける。明示した skipped は SKIP、応答の欠落は ERROR。[複数対象の例](../samples/offline/targets-drift.json) は事前検査 incomplete、実行は合格6件・不一致2件・除外1件 | [PreflightSnapshotTests](../tests/InfraSpecKit.Tests/PreflightSnapshotTests.cs)・[OfflineTestTests](../tests/InfraSpecKit.Tests/OfflineTestTests.cs) |
| [Azure 対応表 JSON](../schemas/azure-bindings.schema.json) | ID、スコープ、型、API 版を送信前に確認。[実測](azure-test.md)は test --azure の明示時に限る。取得失敗は ERROR | [ArmTestTests](../tests/InfraSpecKit.Tests/ArmTestTests.cs) |

[外部定義](catalog-format.md)を省くと API 制約の網羅性は検査しません。`validate samples/widgets.yaml --catalog samples/catalogs` は部分検証で終了 0、`/properties/featureEnabled` を未登録として報告します。`--strict` を加えると ISK406 で終了 1。表示名だけを定義しても API 登録にはなりません。型未登録や API 版違いは別の定義で補わず、厳密検証では ISK407 / ISK408 です。該当する型・API 版で指定したカタログ版がない場合は ISK305、候補が複数で選べない場合は ISK306 です。

[比較規則](offline-test.md)では、設計したキーだけを比較し、欠落・null・false・0・空文字列を区別します。追加確認の exists は null でもノードがあれば合格です。配列は既定で長さと順序を検査します。[キー照合の例](../samples/keyed-arrays.yaml)では指定した配列だけを一意の文字列キーで対応付けます。[ArrayMatchingTests](../tests/InfraSpecKit.Tests/ArrayMatchingTests.cs) と模擬 ARM の検査で確認します。

<a id="保存-json-による任意の再現検査開発版"></a>

## 保存 JSON による任意の再現検査（1.7.0 以降）

1.6.0 の証跡はそのまま利用できます。`compare-results` で保存 JSON を両方とも省略すると、共通設計の扱い、Azure 対応表、ERROR 時の比較結果と終了コードは従来どおりです。[再現検査](cli-reference.md#保存-json-から判定を再現する)では両方の設計を明示し、判定が再現できた場合に限り同じ比較結果を出力します。照合できない場合は終了 2 で比較結果がありません。新しい状態や JSON フィールドは追加していません。[回帰テスト](../tests/InfraSpecKit.Tests/SnapshotReplayTests.cs)

## 設計変更レビュー（1.9.0 以降）

[設計差分を帳票から確認する指定](cli-reference.md#design-review)は任意です。`render` の旧版を省略した場合は変更一覧を追加しません。`diff --markdown` はローカルファイルへの出力を追加し、既定の件数、標準出力、終了コード、証跡形式を維持します。帳票用の移動先や編集候補は証跡 JSON に含めません。[回帰テスト](../tests/InfraSpecKit.Tests/DesignReviewTests.cs)で保護と既存の出力を検査します。

## 変更時の判断

1. [旧版比較](distribution.md#公開版との互換性)で同じ入力に対する終了コード、診断、理由、判定、エビデンスを照合し、新旧の出力を両方のスキーマで検査します。未知の項目を拒否するオブジェクトにフィールドを足す場合や、閉じた status 列挙に値を加える場合は旧版の利用者が読めなくなります。
2. 1.0 系で情報を増やす場合は、既存の既定動作を維持したまま別の形式を明示的に選べるようにします。破壊的変更が必要な場合はメジャー版を上げ、変更履歴に新旧の入力、コマンド、期待結果、移行手順を載せます。例えば判定状態の追加なら、既存の CI 分岐を新しい状態と終了コードにどう対応させるかを示します。
3. 人向け文言、内部の C# 型、セル位置・装飾、ファイルのバイト列、AI の回答は固定しません。判定の意味、読める帳票、保護対象のマスキングは引き続き検査します。

<a id="開発版の比較出力"></a>

## 比較出力（1.8.0 以降）

1.7.0 の証跡をそのまま使用できる。比較 HTML の行数・識別可能な論理 ID 数と移動リンクは表示用。既定の2回比較と再現検査単独では従来の JSON、テキスト、終了コードを維持する。`--markdown` は標準出力を変更しない。

`--match-array-keys` のときだけ [前後のパスを分けた JSON](../schemas/keyed-comparison.schema.json) を使う。履歴は独立した[一覧入力](../schemas/history-manifest.schema.json)と[結果](../schemas/result-history.schema.json)を使う。参照先のスキーマは同じディレクトリに置く。区間数と順序は [CLI の契約](cli-reference.md#history)と[回帰テスト](../tests/InfraSpecKit.Tests/ComparisonHistoryTests.cs)で確認する。
