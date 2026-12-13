# 配布候補の生成と公開判定

[Issue #8](https://github.com/yomacky95/infra-spec-kit/issues/8)・[#9](https://github.com/yomacky95/infra-spec-kit/issues/9)・[#10](https://github.com/yomacky95/infra-spec-kit/issues/10) の手順。成果物の生成と一般公開は別の操作とする。[タグからの配布](tag-release.md)は確認済みの CI 成果物を使う。リポジトリの公開範囲や設定は変更しない。

## ローカルで再現する

コミット済みのクリーンなチェックアウト、.NET 10 SDK、PowerShell 7、Git を使う。最初の復元と RID ごとのランタイムパック取得には通信が必要。対象ディレクトリは新規にする。検証用ファイルと中間出力は Git 管理外に置く。

```powershell
dotnet restore
pwsh -File scripts/Sync-DependencyDocs.ps1
dotnet package list --vulnerable --include-transitive --no-restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
dotnet format --verify-no-changes --no-restore
pwsh -File scripts/New-Distribution.ps1
pwsh -File scripts/Test-Distribution.ps1 -Mode Tool
```

[生成スクリプト](../scripts/New-Distribution.ps1)は Directory.Build.props の版を SDK から取得する。既定の出力先は `artifacts/candidates`。変更する場合は生成時に `-OutputDirectory`、検査時に `-Candidates` で同じフォルダーを指定する。

| ファイル | 内容 |
| --- | --- |
| infraspeckit.0.1.0.nupkg | .NET Tool。CLI、依存 DLL、README、MIT ライセンス、第三者告知 |
| infraspeckit-0.1.0-<RID>.zip | 自己完結型実行ファイル、README、本体と依存のライセンス・告知、同梱ランタイム固有のライセンス・告知 |
| manifest.json | 版、Git コミット、SDK、RID ごとのランタイム版 |
| SHA256SUMS | 上記各ファイルの SHA-256。配布元の真正性は別途確認する |

Linux では候補フォルダー内で `sha256sum -c SHA256SUMS`、macOS では `shasum -a 256 -c SHA256SUMS`、PowerShell では `Get-FileHash -Algorithm SHA256 ファイル名` で照合できる。[検査スクリプト](../scripts/Test-Distribution.ps1)は全モードでマニフェストと候補のハッシュを照合してから実行する。

## 検査モード

- Tool は一時ホームと専用パッケージキャッシュで [dnx](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-exec) と [グローバルインストール](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-install)を試す。SDK が複数ある環境でも global.json の選択を使えるよう `dotnet dnx` を用いる。版は固定し、`--source` でローカルフィードだけを指定する。
- Native は対象 OS・CPU 上で ZIP から取り出した実行ファイルを直接実行する。例は `pwsh -File scripts/Test-Distribution.ps1 -Mode Native -Rid win-x64`。
- Container は Linux 上で Docker と [runtime-deps](https://github.com/dotnet/dotnet-docker/blob/main/README.runtime-deps.md) の Ubuntu 24.04 イメージを使う。例は `pwsh -File scripts/Test-Distribution.ps1 -Mode Container -Rid linux-x64`。コンテナー内に dotnet コマンドと標準のインストール先が存在しないことを検査する。実行中のネットワークは無効にする。

すべての形式で、ソースツリー外から正常な設計、不正な型、存在しないファイルを指定し、終了コード 0・1・2 と JSON を同じ期待値で比較する。外部カタログ併用の変更履歴サンプルを生成して Excel のシートを読み戻す。カタログなしの架空のリソースでも HTML 設計書とテスト仕様書を生成し、文書種別と同じ設定パスの出力を検査する。

各配布形式で `init` を実行し、生成した設計と保存 JSON だけで検証、HTML 出力、構成テストの合格を確認する。その他のオフライン構成テストでは、匿名の保存 JSON を使って合格、差異と除外、入力破損の3通りの終了コード・判定・理由を確認する。設計差分だけの出力と、テスト時の HTML 報告書とエビデンス JSON にも同じ配布検査を適用する。Azure 実測モードは、不正な対応ファイルを認証前に拒否することを配布版で検査する。Azure CLI は実測時に別途必要で、配布物に含めない。

## 対応候補と制限

| RID | GitHub Actions の検証方法 |
| --- | --- |
| linux-x64、linux-arm64 | それぞれの CPU 上の .NET 未導入コンテナー |
| win-x64、win-arm64 | Windows ネイティブ実行 |
| osx-x64、osx-arm64 | macOS ネイティブ実行 |

実際の結果は対象コミットの Actions と[開発記録](development-status.md)で確認する。Windows と macOS のホストには SDK やランタイムが入っている可能性がある。両 OS は .NET がないクリーンな端末で同じ検査を行うまで正式対応の判断を保留する。配布用の署名・公証は未実施。セキュリティ警告を無効化しない。

[単一ファイル](https://learn.microsoft.com/dotnet/core/deploying/single-file/overview)にはネイティブライブラリも含める。OS のシステム依存は残る。Linux は glibc 系で、ICU、OpenSSL、zlib などの[必要な OS パッケージ](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install)を確認する。Alpine 用の musl 版は含まない。実行時に Windows では %TEMP%/.net、Linux・macOS では $HOME/.net に展開する。必要なら `DOTNET_BUNDLE_EXTRACT_BASE_DIR` に他者が書き込めないユーザー専用ディレクトリを指定する。

[ランタイムの更新](https://learn.microsoft.com/dotnet/core/deploying/#self-contained-deployment)時は .NET 10 SDK を更新し、対象の全 RID を再生成する。実際に同梱された runtimeconfig の版と該当パックの nuspec・LICENSE・THIRD-PARTY-NOTICES を照合し、manifest の版が修正済みであることを確認する。新しい版の案内と利用例を更新し、テストと SHA-256 の検査を繰り返す。

## 公開前の確認

1. [CI](../.github/workflows/ci.yml) は配布スクリプト、製品プロジェクト設定、共通 props、配布 README、ライセンス、依存台帳、第三者告知、ワークフローに変更がある PR、手動実行またはリリースからの呼び出しで、通常の検査が成功した後に候補を生成する。検証用 artifact はタグ実行で7日間、それ以外は1日間保管する。公開にはタグの実行で検証した成果物を使う。
2. 所有者側で全ブランチとタグを取得し、認証済み gh、Gitleaks 8.30.1 と PowerShell 7 で下記を実行する。GitHub の読み取り権限を要するため、フォークや PR のコードにトークンを渡す CI ジョブにはしない。
3. [検査スクリプト](../scripts/Test-Disclosure.ps1) は浅い履歴を拒否し、取得済みの全参照からたどれるコミット、マージ差分、メッセージ、パス、著者・コミッターのメールを検査する。`-IncludeGitHub` で Issue と PR の本文・コメント・レビューと完了済み Actions ログ、`-Candidates` で指定した配布物を検査する。GitHub の成果物や添付ファイルを自動取得する機能はない。期限切れログ、過去の添付ファイル、バイナリ内部、検査パターン外の個人情報・ホスト名は別途点検する。失効して読めない資料を検証済みと扱わない。
4. [SECURITY.md](../SECURITY.md) の非公開連絡経路、配布先とパッケージ名の所有権、署名、同梱物と再現手順を確認する。公開範囲変更、NuGet.org 送信、GitHub Releases 作成はそれぞれ所有者の明示承認を得る。

```powershell
pwsh -File scripts/Test-Disclosure.ps1 -Candidates artifacts/candidates -IncludeGitHub
```
