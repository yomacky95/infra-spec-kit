# アーキテクチャ

```text
CLI (ファイル、引数、出力、終了コード)
  ├─ Core（YAML イベント → JSON 値と位置索引 → 検証 → 診断と出力用の設計情報）
  ├─ 事前検査（Core で設計と式を検証 → 任意で保存 JSON または Azure 対応表を照合 → PreflightResult）
  ├─ CLI/Azure（ローカル対応ファイルの照合 → AzureCliCredential → ARM GET）
  ├─ Core（OfflineTest または取得層 → ResourceTest → ResourceComparison で型付きの期待値と照合）
  ├─ CLI/Html（Core の出力用モデル → HTML 設計書・テスト仕様書）
  ├─ Core/ReviewPlan → CLI（設計差分と判定 → HTML 報告書・JSON エビデンス）
  └─ Excel（Core の出力用モデル → ClosedXML → XLSX ストリーム）
Tests → CLI / Core / Excel + samples + 診断 Schema
```

CLI は UTF-8 を読み、Core にテキストとファイル名を渡す。Core は環境変数やネットワークを参照しない。位置索引のキーは JSON Pointer。構文が壊れている場合は後続の検証を実行しない。CLI が結果をテキストまたは JSON に変換する。スキーマはビルド時に同梱し、カレントディレクトリに依存させない。

CLI の `LocalFiles` がパス形式の確認、UTF-8 入力、定義ファイルの列挙、一時ファイルからの出力を担当する。Core では `StrictJson.TypeName` が型の表記を統一し、`Catalog.IsSensitive` と `Redaction` が機密項目の表示を制御する。診断の行・列は元のパスで取得してから、出力に含める子キーを制限する。

## 外部カタログの読み込み

CLI が指定されたローカルファイルを読み、Core に名前と内容を渡す。設計とカタログは同じ YAML パーサーと診断処理を使い、スキーマを個別に適用する。各カタログは API 定義、表示情報、組織ポリシーを別々の JSON Pointer 索引に保持する。照合には provider、リソース型、API 版、カタログ版を使い、設計値は変更しない。[版と競合の規則](catalog-format.md)に従い、未登録パスを報告する。

`SpecificationValidator` はリソースの論理 ID 重複を検出し、各リソースのカタログを選択する。`ResourceValidator` は設計値を再帰的にたどり、型・許容値と組織ルールを独立に適用する。必須パスの存在判定と値の検査を分け、欠落した項目には一番近い親の位置を使う。未登録パスの報告と厳密検証は同じ走査結果を使う。

`catalog scaffold` はカタログなしの `ReadDesign` から帳票と共通の保護済みパスを得る。Core の `CatalogScaffold` が照合キーごとにパスをまとめ、生成した全ファイルを `Catalog.Read` で再検証してから CLI に渡す。CLI はローカル出力を担当し、途中で失敗した場合は今回作成したファイルだけを取り消す。

`catalog coverage` と編集箇所の分類は Core の [CatalogEditPlan](../src/InfraSpecKit.Core/CatalogCoverage.cs) で同じ `ReadDesign` の結果を使う。`DesignReader` が保護済みの帳票項目に `display` への登録有無を記録する。API の未登録パスは分類に使わない。`CatalogCoverage` は従来の集計だけを返し、CLI のテキストと [JSON](../schemas/catalog-coverage.schema.json) に編集情報を加えない。

- provider・型・API 版が一致したグループで、日本語名の不足をパスごとに分類する。`display` 未登録なら追加、英語名のみかパスと同じ仮名なら修正。名前が非表示か値が保護された不足項目は要確認とし、同一パスのどれかが要確認ならそれを優先する。既に表示名があれば提案しない。
- 型未登録・API 版違いはグループの照合結果と不足パスだけを残す。無効な入力や安全に表示できない識別子があれば全グループを破棄し、エラーコードだけを返す。編集案に値やラベルは含めない。

CLI は全グループの検証後に [`catalog plan`](cli-reference.md#表示カタログの編集箇所を確認する) で編集箇所を表示する。既定のテキストでは入力エラー時に標準エラーにコードを示す。`--format json` では同じ編集案から照合情報とパス・編集種別だけを[専用形式](../schemas/catalog-plan.schema.json)に写す。未一致のグループでは編集案を空にし、入力エラー時は全グループを破棄してコードを返す。`catalog coverage` は同じ処理で得た `ToCoverage()` の結果を既存形式で出力する。

## 帳票出力

`render` と `validate` は同じ検証処理を通る。`ReadDesign` は検証に成功した場合だけ、同じ JSON 値と照合済みカタログを `DesignReader` に渡す。マスキング・表示情報の解決と Excel の書式設定を分離する。CLI が出力先を管理し、Core は Excel ライブラリに依存しない。

`HtmlRenderer` も同じ設計情報を使い、設定ごとの JSON Pointer と追加確認の JSONPath を分けて表示する。表示順と出力先の制御は両 HTML 形式で共通。実測値の取得やテストの実行は行わない。

## AI エージェントの連携

導入時には「実行環境」節の例に限り、説明、NuGet の表示とリンク先、dnx の指定を実行版に合わせる。機能の初出や各版の制約を保つため、本文中の同じ版番号を一括置換しない。[導入テスト](../tests/InfraSpecKit.Tests/SkillInstallTests.cs)は原文と実行版が異なる状態で検査する。

CLI の `SkillInstaller` はリポジトリの Skill と既存のスキーマ・サンプルを埋め込みリソースから作業用ディレクトリへ展開する。SKILL.md のリポジトリ参照を同梱資料に向け、完了後に導入先へ移動する。公式 ARM 定義を参照するのは設計を支援するエージェントで、CLI の導入処理、Core の検証、保存 JSON の比較にネットワーク依存は追加しない。

## テスト証跡の比較

`compare-results` は前後それぞれの設計と証跡から Core の `RecordedRun` を作る。保存 JSON の照合を選択した場合だけ、CLI がローカルから読み取った入力を `MatchesSnapshot` に渡す。両回の照合が成功したら、通常と同じ `ResultComparison.Compare` に元の記録を渡す。再現した結果で証跡を書き換えない。

## 拡張の境界

```text
設計 YAML → 基本構造検証 → 型・値を保持した仕様 ─┬→ 帳票生成
                           ↑                     └→ 汎用比較 → 結果 → 報告書
           任意の制約・組織ポリシー                     ↑
                                             保存 JSON または ARM GET
```

設計 YAML だけで基本検証、帳票生成、汎用比較に必要な期待値を得る。比較には別途、実測データが必要となる。外部の API 定義と組織ポリシーは検査を追加し、表示情報は出力に使う。表示名の欠落時はパスに戻す。どの定義も設計値を変更しない。

[`preflight --snapshot`](offline-test.md#保存-json-の事前検査) と `test --snapshot` は Core の `SnapshotBindings` で応答と除外指定を設計上のリソースに対応付ける。事前検査は対応の診断で終了する。構成テストでは[保存 JSON](offline-test.md) と [ARM GET](azure-test.md) が同じ比較処理に応答を渡す。取得失敗は ERROR とし、秘密は収集しない。比較結果はカタログなしでも期待値と実測値を出力しない。

`diff` と `test --baseline` は共通の `ReviewPlan` でリソースを対応付け、`DesignComparison` で新旧の設計を比較する。両版の配列規則が一致した場合は `ResourceComparison` と共通の `ArrayMatching` で要素の索引を作る。CLI は新旧の要件と変更を記録した ReviewPlan と、テストを実行した場合の ComparisonResult を同じ ReviewDocument に格納する。HTML と JSON の生成時にリソースを再取得しない。

[`preflight --azure`](azure-test.md#対応表のオフライン検査) と `test --azure` は CLI の `ArmBindings` で全リソースの対応を照合する。事前検査を担当する `PreflightCommand` には認証・取得処理を渡さない。認証情報を要求して GET を送るのは `test` の `ArmTest` に限定する。

## 設計判断

- [0001 CLI と Core](adr/0001-scope.md) · [0002 YAML と JSON Schema](adr/0002-validation.md) · [0003 ライセンス](adr/0003-license.md)
- [0004 汎用エンジン](adr/0004-resource-agnostic-engine.md) · [0005 外部カタログ](adr/0005-external-catalogs.md) · [0006 CLI 配布](adr/0006-cli-distribution.md)
- [0007 Excel 出力と機密値保護](adr/0007-excel-rendering.md) · [0008 管理対象と表示定義](adr/0008-management-targets.md)
- [0009 HTML 設計書とテスト仕様書](adr/0009-html-reports.md)
- [0010 オフライン比較](adr/0010-offline-test.md) · [0015 配列のキー照合](adr/0015-array-matching.md)
- [0011 ARM GET](adr/0011-arm-get.md)
- [0012 設計差分と判定の関連付け](adr/0012-review-evidence.md)
- [0013 CI 成果物の配布と公開承認](adr/0013-release.md) · [0014 タグ起点の配布](adr/0014-tag-release.md)
- [0016 表示定義だけのカタログ](adr/0016-display-only-catalogs.md) · [0017 表示カタログの生成](adr/0017-catalog-scaffold.md)
- [0018 帳票の表示名の不足確認](adr/0018-catalog-coverage.md)
- [0019 構成テストの事前検査](adr/0019-preflight.md)
- [0020 テスト結果の比較](adr/0020-result-comparison.md) · [0021 保存 JSON による判定の再現](adr/0021-snapshot-replay.md)
- [0022 キー付き配列と隣接する実行の比較](adr/0022-history.md)
