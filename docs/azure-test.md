# Azure のリソースを読み取り専用で検査する

`test --azure` は明示した Azure Resource Manager（ARM）のリソースを1件ずつ GET し、[保存 JSON と同じ規則](offline-test.md)で判定する。取得先と API 版は利用者が指定する。自動探索や応答ファイルの作成は行わない。

## 事前準備

1. 実測する端末に [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) を用意し、[読み取り権限のあるアカウントでログイン](https://learn.microsoft.com/cli/azure/authenticate-azure-cli-interactively)する。対象のテナントを確認し、必要なリソースの読み取りに絞った権限を使う。認証には [AzureCliCredential](https://learn.microsoft.com/dotnet/api/azure.identity.azureclicredential) だけを使う。単体実行版でも実測時には Azure CLI が必要。
2. 選択した型・API 版の GET が秘密を返さないことを公式仕様で確認する。機密データを含む構成やタグを持つリソースは対象にしない。確認できない場合は[匿名化した保存データ](offline-test.md)を使う。
3. [設計 YAML](../samples/storage.yaml) を `design.local.yaml` にコピーし、実際のリソース名、所属、設計値を記入する。論理 ID は設計内の短い参照名を使い、実 ID は転記しない。
4. [対応ファイル](../schemas/azure-bindings.schema.json)を UTF-8 の `azure.local.json` として作成する。下記のゼロ GUID は送信前に拒否されるので、自分のサブスクリプション ID に置き換える。例の名前とグループも設計に合わせる。

```json
{
  "resources": {
    "storage-main": {
      "resourceId": "/subscriptions/00000000-0000-0000-0000-000000000000/resourceGroups/rg-sample-prod/providers/Microsoft.Storage/storageAccounts/stsampleprod001",
      "apiVersion": "2025-08-01"
    }
  }
}
```

```sh
infraspeckit validate design.local.yaml
infraspeckit test design.local.yaml --azure azure.local.json --format json
```

`--format` を省くとテキストを出力する。設計ファイルや対応ファイルを Git に含めない。通常の開発・自動テストでは Azure にログインする必要はない。

## 送信前の照合

- `resources` のキーは全リソースの論理 ID と大文字小文字まで一致させる。不足、余分なキー、重複、同じ実 ID への二重割り当てを認めない。除外と混在プロバイダーは実測モードでは扱わない。
- 設計 1.0 は `target`、1.1 は各リソースの参照先の `scope` を使う。型、名前、リソースグループを大文字小文字を区別せず照合する。サブスクリプションは GUID の一致を確認する。`${AZURE_SUBSCRIPTION_ID}` のような変数形式は対応ファイルの GUID に結び付ける。同じ記号への複数の GUID は拒否し、環境変数は読み取らない。
- API 版は `YYYY-MM-DD` または `YYYY-MM-DD-preview`。対応ファイルと YAML で完全一致が必要。自動選択や別版への切り替えはしない。
- Azure パブリッククラウドのリソースグループ直下の `Microsoft.<名前空間>/<型>` に限定する。構文の範囲は[スキーマ](../schemas/azure-bindings.schema.json)を参照。子リソース、拡張リソース、操作用パス、秘密取得を示す型名、URL、クエリ、エンコードした区切り文字は受け付けない。型名検査だけで任意の応答内容の安全性を保証することはできない。
- 照合に失敗した場合は全件の取得を開始しない。照合後は `https://management.azure.com` に対して YAML 順に GET を送る。クエリは `api-version` のみ。リダイレクトを追わず、再試行やトークンの自動更新は行わない。認証と各リクエストの上限はそれぞれ30秒、応答は1件8 MiB まで。

## 結果の見方

結果の形式と終了コードは [test](cli-reference.md#構成テスト) 共通。リソース取得の失敗は ERROR（終了 2）として記録し、他のリソースの検査を続ける。設定の不一致は FAIL（終了 1）。論理 ID、項目パス、判定、理由を確認できる。トークン、対応ファイルの ARM ID、応答本文、実測値、例外本文は結果に含めない。

| 理由 | 確認する内容 |
| --- | --- |
| invalidBindings | ID、API 版、所属、重複、JSON 形式 |
| authenticationFailed | Azure CLI の導入、ログイン状態、テナント |
| accessDenied | 401 または 403。認証と読み取り権限 |
| resourceNotFound | 404。リソース ID と API 版 |
| throttled | 429。時間を置いてから再検査 |
| collectionTimeout / collectionFailed | 通信時間、応答サイズ、リダイレクト、その他の HTTP エラー |
| invalidResponse | JSON の破損や重複キー、エラー本文、応答の id が要求した ID と異なる場合 |

[Storage Account の GET](https://learn.microsoft.com/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01) と [仮想ネットワークの GET](https://learn.microsoft.com/rest/api/virtualnetwork/virtual-networks/get?view=rest-virtualnetwork-2026-03-01) は同じ取得処理のモックテストに使用している。実環境での疎通確認は Storage Account 1件に限る。同じ実測から [HTML 報告書と JSON エビデンス](review.md) を生成する場合は `--report` と `--evidence` を指定する。
