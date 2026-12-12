# ADR 0001 — ローカル CLI と検証ライブラリ

採用。2026-12-12

MVP の最初の確認点は、単一ファイルをクラウド認証なしで機械的に検証できること。CLI、Core、テストの3プロジェクトで開始する。YAML のみを正本とし、生成物を入力に使わない。Azure SDK、帳票ライブラリ、プラグイン機構は必要になった時点で選定する。

.NET 10 の範囲で最新のインストール済み SDK を使い、NuGet は [Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) で管理する。テストは [.NET 10 の Microsoft.Testing.Platform](https://learn.microsoft.com/dotnet/core/tools/dotnet-test) と xUnit v3 を使う。
