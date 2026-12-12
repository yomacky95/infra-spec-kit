# ロードマップ

- M1 — YAML 読み込み、構造検証、診断契約、CI。
- M2 — Storage Account カタログと検証。
- M3 — Excel 出力と再現手順の確認で MVP 完了。
- 以降 — HTML・テスト仕様書、オフライン比較、読み取り専用 ARM 取得、報告書と差分。Key Vault、Virtual Network、NSG、App Service Plan、App Service を順次検討。

[進捗](development-status.md)

## OSS 公開の目標

M3 までは Private で開発し、MVP 完成時に 0.1.0 の公開を判断する。公開前に README の再現性、ライセンスと同梱物、脆弱性の報告窓口を確認する。Git の全履歴、Issues、PR、Actions のログと成果物も機密情報の検査対象とする。公開範囲の変更とリリースは所有者の明示的な承認後に行う。

## GitHub Issue 候補

下記は計画用の仮番号。GitHub Issues に登録した作業は、各 Issue で進捗を管理する。

| ID | Milestone | 作業と完了条件 | 依存 |
| --- | --- | --- | --- |
| I01 | M1 | .NET 10、CPM、CI を整備し、資格情報なしでビルドできる | — |
| I02 | M1 | YAML の型・位置を保持し、重複・構文エラーを拒否する | I01 |
| I03 | M1 | validate と両スキーマを実装し、正常・異常サンプルの JSON と終了コードをテストする | I02 |
| I04 | M2 | Storage Account の公式 GET 仕様を照合し、カタログスキーマ、版付き定義、日英表示と組織ポリシーを分離してテストする | I03 |
| I05 | M2 | expected の型、許容値、未知項目、必須設計項目と論理 ID の重複を診断する | I04 |
| I06 | M3 | render で表紙、一覧、種別別シートを出力し、分類、日英表示、パス、値、理由、要件、備考と表示名欠落時の代替をセル単位でテストする | I05 |
| I07 | M3 | README の一連の手順をクリーン環境の CI で確認し、MVP 受け入れ条件を点検する | I06 |
