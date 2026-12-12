# 開発への参加

main から Issue ごとに短命な feature/ または fix/ ブランチを作る。[ロードマップ](docs/roadmap.md)から対象 Issue の受け入れ条件を確認する。コミットは Conventional Commits（例 `feat: validate YAML structure`）に従う。

新しいリソース型は原則として YAML で追加する。特定の型への依存を避けるため、架空の型と公式サンプルの両方で動作を確認する。[汎用エンジンの原則](docs/adr/0004-resource-agnostic-engine.md)も参照する。

[README](README.md) の手順と `dotnet format --verify-no-changes` を実行し、PR に確認結果を記載する。仕様変更にはスキーマと異常系テストを含め、重要な判断は docs/adr に残す。パッケージ版は Directory.Packages.props で管理し、ライセンスの変更を確認する。

## NuGet 依存の変更

依存の追加・更新・削除時は、Dependabot の PR も含めて[依存台帳の更新手順](docs/dependencies.md#更新と検証)に従う。推移的依存やテスト専用の変更も対象とし、[第三者告知](THIRD-PARTY-NOTICES.md)と一緒に同じ PR で更新する。利用条件が不明な場合は確認できるまで採用を保留する。Codex からは `$update-nuget-notices` を利用できる。
