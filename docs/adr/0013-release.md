# ADR 0013 — 検証した CI 成果物を配布先ごとに公開する

採用。2026-12-13。起動方法と公開承認は [ADR 0014](0014-tag-release.md) で更新。

[ADR 0006](0006-cli-distribution.md) の配布候補を再利用する。同じ版の再ビルドでも SDK や同梱ランタイムの違いで内容が変わり得る。公開の単位は main の手動 CI が生成して6環境で検証した1組の成果物とする。

- [Release](../../.github/workflows/release.yml) は手動専用で、既定は読み取り専用のプレビュー。リリースノートは CHANGELOG の該当版から生成する。タグ作成は独立した操作とする。
- 実行元、コミット、CI の終了結果、GitHub が記録した ZIP のダイジェスト、内部の全ファイルと SHA-256 を検査する。認証の根拠は保護されたリポジトリと実行元。ハッシュ照合は配布者の電子署名を提供しない。
- 公開時は Public、タグ、配布先別の承認済み CI 実行 ID を再確認する。NuGet は専用の Environment と OIDC、GitHub Releases は別の Environment と contents 書き込み権限を使う。長期の NuGet API キーを保存しない。
- 実行 ID の確認は誤操作対策。レビュー権限の分離には GitHub のブランチ、タグ、Environment の保護も設定する。両サイトへの配布は独立しており、部分的な成功からの復旧は[手順書](../release.md)に従う。
