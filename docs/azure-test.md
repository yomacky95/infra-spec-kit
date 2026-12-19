# Azure のリソースを読み取り専用で検査する

`test --azure` は明示した Azure Resource Manager（ARM）のリソースを1件ずつ GET し、[保存 JSON と同じ規則](offline-test.md)で判定する。取得先と API 版は利用者が指定する。自動探索や応答ファイルの作成は行わない。

対象は **Azure パブリッククラウドのリソースグループ直下**。認証には Azure CLI のログインだけを使う。管理グループやサブスクリプション直下、子・拡張リソース、一覧取得、鍵の取得、更新・削除、テナントの自動切り替えは対象外。[送信前の照合](#送信前の照合)と[今回の検証範囲](#受け入れ検査の記録)を確認してから利用する。

## 対応表のオフライン検査

0.4.0 で追加した [`preflight --azure`](cli-reference.md#構成テストの事前検査) は、設計 YAML とローカルの対応表を照合する。Azure CLI やログインは不要。認証、通信、設定値の比較は行わない。[サンプル](tutorial.md#準備)の `samples` があるフォルダーで実行する。

```sh
infraspeckit preflight samples/storage.yaml --azure samples/offline/storage.bindings.json --format json
```

[同梱の対応表](../samples/offline/storage.bindings.json)は架空の ID を使った事前検査専用の例。実測には使用しない。手元の設計と照合するときは、2つのパスを自分の YAML と対応ファイルに置き換える。

```json
{
  "status": "ready",
  "assertionsChecked": 1,
  "diagnostics": [],
  "scope": "azure",
  "testExecuted": false,
  "notChecked": ["resourceExistence", "permissions", "getResponseSafety"]
}
```

終了 0 は、設計と対応表が[送信前の照合](#送信前の照合)に通ったことを示す。リソースの存在、読み取り権限、GET 応答に秘密が含まれないことは未確認。API 版は形式と設計との一致を調べる。実際に利用できる版かどうかは判定しない。

不備があれば終了 1。例えば、対応表のコピーで API 版を `2025-08-02` に変えると `apiVersionMismatch` と `/resources/0` が返る。添字は設計の記載順で 0 始まり。ファイルの読込失敗や引数エラーは終了 2 になる。

| 診断コード | 確認する箇所 |
| --- | --- |
| `invalidJson` / `duplicateKey` | JSON の構文、Unicode、入れ子を含む重複キー |
| `invalidBindings` / `invalidBinding` | ルートの `resources` オブジェクトと各要素の `resourceId`・`apiVersion` |
| `missingBinding` / `unexpectedBinding` | 設計と対応表の論理 ID の過不足、大文字小文字 |
| `unsupportedProvider` / `invalidLogicalId` | Azure 以外の対象の混在、論理 ID への ARM ID の混入 |
| `invalidApiVersion` / `apiVersionMismatch` | 設計の API 版の日付・形式と対応表との一致 |
| `invalidResourceId` / `duplicateResourceId` / `restrictedType` | ARM ID の形式、子リソース、重複割り当て、禁止対象 |
| `resourceTypeMismatch` / `nameMismatch` / `resourceGroupMismatch` | 型、名前、リソースグループ |
| `invalidSubscription` / `subscriptionMismatch` / `placeholderConflict` | ゼロ GUID、設計との不一致、同じプレースホルダーへの異なる GUID の指定 |

設計の基本検証に失敗した場合は照合に進まない。照合では設計順に各対象の最初の不備を示す。対応表だけにある ID はまとめて `unexpectedBinding` とし、設計上の位置がない診断の `path` は `null` になる。実 ID や URL は表示しない。

## 事前準備

1. 実測する端末に [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) を用意する。認証には [AzureCliCredential](https://learn.microsoft.com/dotnet/api/azure.identity.azureclicredential) だけを使う。単体実行版でも実測時には Azure CLI が必要。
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
infraspeckit preflight design.local.yaml --azure azure.local.json --format json
```

ここまでの検査はログイン不要。所有者が指定した既存の対象と API 版について読み取りの承認を得た後、対象のテナントを確認し、[必要な読み取り権限に絞ったアカウントでログイン](https://learn.microsoft.com/cli/azure/authenticate-azure-cli-interactively)して次を実行する。

```sh
infraspeckit test design.local.yaml --azure azure.local.json --format json
```

`--format` を省くとテキストを出力する。設計ファイルや対応ファイルを Git に含めない。通常の開発・自動テストでは Azure にログインする必要はない。

## 送信前の照合

- `resources` のキーは全リソースの論理 ID と大文字小文字まで一致させる。不足、余分なキー、重複、同じ実 ID への二重割り当てを認めない。除外と混在プロバイダーは実測モードでは扱わない。
- 設計 1.0 は `target`、1.1 は各リソースの参照先の `scope` を使う。型、名前、リソースグループを大文字小文字を区別せず照合する。サブスクリプションは GUID の一致を確認する。`${AZURE_SUBSCRIPTION_ID}` のような変数形式は対応ファイルの GUID に結び付ける。同じ記号への複数の GUID は拒否し、環境変数は読み取らない。
- API 版は `YYYY-MM-DD` または `YYYY-MM-DD-preview`。対応ファイルと YAML で完全一致が必要。自動選択や別版への切り替えはしない。
- Azure パブリッククラウドのリソースグループ直下の `Microsoft.<名前空間>/<型>` に限定する。構文の範囲は[スキーマ](../schemas/azure-bindings.schema.json)を参照。子リソース、拡張リソース、操作用パス、秘密取得を示す型名、URL、クエリ、エンコードした区切り文字は受け付けない。型名検査だけで任意の応答内容の安全性を保証することはできない。
- 照合に失敗した場合は全件の取得を開始しない。照合後の認証と通信は `test --azure` でのみ行う。`https://management.azure.com` に対して YAML 順に GET を送る。クエリは `api-version` のみ。リダイレクトを追わず、再試行やトークンの自動更新は行わない。認証と各リクエストの上限はそれぞれ30秒、応答は1件8 MiB まで。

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

応答に `id` がある場合は要求した ARM ID と大文字小文字を区別せず照合する。`id` がない応答も比較対象になる。設計上の論理 ID と項目パスは結果に残るので、秘密や実 ID を使わない。同じ実測から [HTML 報告書と JSON エビデンス](review.md) を生成する場合は `--report` と `--evidence` を指定する。

## サンプルと公式 GET 仕様の照合

[Storage の設計](../samples/storage.yaml)を [Storage Accounts - Get Properties（2025-08-01）](https://learn.microsoft.com/en-us/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01) の応答定義と照合した。パスは GET 応答のルートを起点とする。表の値はサンプルの期待値で、応答で省略された場合は補わない。

| パス | 応答の型 | 設計で確認すること |
| --- | --- | --- |
| `/location` | 文字列 | リージョンが `japaneast` |
| `/kind` | 文字列 | アカウントの種類が `StorageV2` |
| `/sku/name` | 文字列 | SKU が `Standard_ZRS` |
| `/properties/minimumTlsVersion` | 文字列 | TLS の下限が `TLS1_2` |
| `/properties/publicNetworkAccess` | 文字列 | 公開ネットワーク接続が `Disabled` |
| `/properties/allowBlobPublicAccess` | 真偽値 | Blob の匿名アクセス許可が `false` |
| `/properties/supportsHttpsTrafficOnly` | 真偽値 | HTTPS の必須化が `true` |
| `$.tags.Owner` | `tags` はオブジェクト | 追加確認 ST-001 で利用者定義のキーの存在だけを調べる |

設計値7件と追加確認1件はいずれも同じ応答から検査できる。`Owner` は Azure が付与を保証する項目ではない。データプレーンの疎通、実効権限、特定リージョンでの SKU の提供状況は判定しない。

複数型の模擬テストでは [Virtual Networks - Get（2026-03-01）](https://learn.microsoft.com/en-us/rest/api/virtualnetwork/virtual-networks/get?view=rest-virtualnetwork-2026-03-01) の `properties.addressSpace.addressPrefixes`（文字列の配列）も使う。架空型はローカルのテスト専用とする。

## 受け入れ検査の記録

[Issue #89](https://github.com/yomacky95/infra-spec-kit/issues/89) の検査には CLI [`0.6.0+d76ff38`](https://github.com/yomacky95/infra-spec-kit/commit/d76ff383290bfb18846c74c0e35429c2d4c925e8)（開発ビルド、コミットは短縮表記）を使用した。

### Azure 実測

実測済み。対象は `Microsoft.Storage/storageAccounts` 1件、API 版 `2025-08-01`。

| 検査 | 合格 | 不一致 | エラー | 除外 | CLI 終了コード |
| --- | --- | --- | --- | --- | --- |
| 1回目 | 4 | 0 | 0 | 0 | 0 |
| 2回目（設計コピーのみ変更） | 3 | 1 | 0 | 0 | 1 |

他の種別・版、複数サブスクリプション、異常応答は今回の実測範囲外。正式対応に含める範囲は [#92 の公開判断](https://github.com/yomacky95/infra-spec-kit/issues/92)で決める。

### オフライン検査

以下は実測とは別の [Storage サンプル](../samples/storage.yaml)を使った結果。

| 操作 | 結果 | CLI 終了コード |
| --- | --- | --- |
| サンプル対応表で事前検査 | ready、実行なし | 0 |
| 対応表のコピーだけ API 版を変更 | apiVersionMismatch、実行なし | 1 |
| [保存 JSON](../samples/offline/storage.json) と設計を比較 | 合格8件 | 0 |
| 設計のコピーで `allowBlobPublicAccess` だけを true に変更し同じ JSON と比較 | 合格7件、不一致1件 | 1 |

### 自動テスト

通常の CI は Azure 認証不要。リポジトリのルートで次を実行すると [事前検査](../tests/InfraSpecKit.Tests/ArmPreflightTests.cs) と [模擬 GET](../tests/InfraSpecKit.Tests/ArmTestTests.cs) だけを再検査できる。

```sh
dotnet test -c Release --filter-class InfraSpecKit.Tests.ArmTestTests
```

- 事前検査と不正な対応表でのテストは認証・送信ともに0回。最後の対象だけに不備があっても、先頭の対象を取得しない。
- [実際に使う HTTP ハンドラー](../src/InfraSpecKit.Cli/Azure/ArmTest.cs)で自動転送と Cookie が無効。模擬 302・307・308 は1回の要求で `collectionFailed`。取得失敗や不正応答は ERROR とし、後続のリソースも検査する。認証・通信例外や応答に入れた検査用の値が診断に残らないことを確認する。
- 単一対象と複数サブスクリプションの模擬応答で、保存 JSON と各判定の順序、論理 ID、パス、状態、理由が一致する。合格と不一致の両方を確認する。

### 実測を再現するときの注意

同一対象・同一版への2回の GET について別途承認を得る。初回の一致を確認し、ローカルの設計コピーの期待値だけを1か所変えて再検査する。対象の設定変更、秘密の取得、応答原本の保存は行わない。共有記録は実測の有無、CLI 版、種別、API 版、件数、終了コードに限る。実 ID、テナント情報、認証情報、対応表、実測帳票は公開 Issue や CI に載せない。
