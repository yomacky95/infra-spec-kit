# InfraSpecKit への貢献

## 不具合と提案

既存の Issue を確認し、利用した CLI の版、OS、最小の匿名データ、期待する動作と終了コードを記入してください。認証情報・実データ・脆弱性の詳細は送らず、[セキュリティ方針](SECURITY.md)を確認してください。

## 実装の進め方

- [ロードマップ](docs/roadmap.md)と Issue の受け入れ条件を確認し、最新の `main` から `feature/` または `fix/` ブランチを作ります。原則として Issue ごとに分け、関連する変更をまとめる場合はコミットを目的別にします。`feat:`、`fix:`、`docs:`、`test:` などの Conventional Commits を使います。
- [設計方針](docs/architecture.md)に沿って、モデルと比較処理を CLI、クラウド、帳票から分離します。新しい型はまず YAML と任意の外部カタログで表現します。書式変更ではサンプルと JSON Schema も更新します。
- [汎用エンジンの原則](docs/adr/0004-resource-agnostic-engine.md)に沿い、架空の型と Storage Account 例の両方で確認します。重要な設計判断は `docs/adr/` に残します。
- テストは成功、入力不備、境界値を含め、クラウド認証がない環境で実行できるようにします。Azure の応答はモックまたは匿名サンプルで用意します。

## NuGet 依存の変更

パッケージ版は Directory.Packages.props で管理します。Dependabot の PR を含む追加・更新・削除では [依存台帳の更新手順](docs/dependencies.md#更新と検証)に従い、推移的依存とテスト専用の依存も含めて [第三者告知](THIRD-PARTY-NOTICES.md)と同じ PR で更新します。利用条件が不明な場合は確認まで採用を保留します。Codex では [`$update-nuget-notices`](.agents/skills/update-nuget-notices/SKILL.md) を利用できます。

## 手元の検証

リポジトリのルートで .NET 10 SDK と PowerShell 7 を使用します。

```sh
dotnet restore
dotnet build --no-restore -c Release
dotnet test --no-build -c Release
dotnet format --verify-no-changes --no-restore
pwsh -File scripts/Sync-DependencyDocs.ps1
dotnet package list --vulnerable --include-transitive --no-restore
```

[チュートリアル](docs/tutorial.md)で利用者の操作を再現し、変更した機能の出力と制限を確認します。配布に関わる場合は [各形式の実行検査](docs/distribution.md)も行います。

## PR を作る前に

```sh
git status --short --untracked-files=all
git diff --cached --check
git diff --cached
```

公開したくないメールアドレスを使わないようコミット前に著者・コミッターの設定を確認してください。出力、ローカル設定、個人情報を除き、共有履歴の改変や強制 push は避けます。PR には関連 Issue、実行した検査、互換性、未確認事項を記載してください。公開可否は別途判断します。
