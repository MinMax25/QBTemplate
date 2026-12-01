# QBTemplate アーキテクチャ

更新者：ClaudeC
最終更新日時：2026-12-01 12:46

QBTemplateの全体構成、責務分担、DI、共通ライブラリ `libQBAvalonia` との関係を説明します。概要とビルド方法は [README](../README.md) を参照してください。

## 全体構成

QBTemplateはC#・Avalonia（Fluentテーマ）のアプリケーションで、MVVMにはCommunityToolkit.Mvvm、ホストとDIにはMicrosoft.Extensions.Hostingを使います。共通部品は別リポジトリの `libQBAvalonia` にあり、QBTemplateはProjectReferenceで参照します。配置方法は [README](../README.md) の「開発環境の準備」を参照してください。

```text
QBTemplate/
├── QBTemplate/            アプリ本体
│   ├── App.axaml.cs       起動・終了処理、DI登録
│   ├── Behaviors/         DataGridなどに付けるBehavior
│   ├── Contracts/         サービス・ViewModel・Viewのインターフェース
│   ├── Converters/        値コンバーター、国旗画像の提供
│   ├── Extensions/        拡張メソッド
│   ├── Models/            設定データ、起動オプション、ページ種別
│   ├── Services/          設定、通知、ナビゲーション、ページ管理、テーマ切り替え
│   ├── Styles/            スタイル・リソース辞書
│   ├── Utilities/         単一起動の制御（Mutex、パイプ）、Windowsの前面化補助
│   ├── ViewModels/        ViewModelと表示補助クラス
│   ├── Views/             View（ShellWindow、用途別サンプル、About）
│   ├── Languages/         外部言語パックの配置先（実行時に読み込む）
│   ├── LanguagePacks/     言語パックのサンプル（配布物には含めない）
│   └── Resources/         アイコン、国旗、マニュアル、ライセンス
├── tests/libQBAvalonia.Tests/   テスト（Core/・Demo/・Support/・Templates/）
├── tools/settings/        設定コードの生成ツール（Python）
├── tools/localization/    翻訳の検査と作業支援ツール（Python）
└── docs/                  本ドキュメント
```

## 責務分担

| 領域 | QBTemplate（アプリ） | libQBAvalonia（共通ライブラリ） |
|---|---|---|
| DI属性 | 属性を走査してサービスを登録する（`App.ConfigureServices`） | 属性の定義（`Attributes/DIAttributes.cs`） |
| ナビゲーション | `NavigationService`、`PageService`、`PageRegistration` | `DIPage` 属性と `PageCacheMode` |
| 設定 | 項目の定義と生成コード（[Settings](Settings.md)）、`AppSettings`、`SettingService`、保存失敗の記録（`ShutdownErrorStore`）、通知文言（`StartupNotice`） | `ISettingStore<T>`、`TomlSettingStore<T>`、読み込み結果・例外 |
| ローカライズ | リソース（`Resources.resx`）、言語切り替えUI、通知文言 | `LocalizationManager`、`LocExtension`、言語パックの検証 |
| ダイアログ・ウィンドウ | 文言の差し替え（`RegisterDialogTexts`） | `DialogService`、`WindowService`、`GenericDialog`、Progress表示 |

ライブラリは「仕組み」と「異常を分類して伝えること」を担い、画面表示・通知文言・起動を継続するか中止するかの判断はアプリ側が担います。

## DI

DIコンテナはMicrosoft.Extensions.DependencyInjectionを使います。`App.ConfigureServices` が次の2通りで登録します。

- 手動登録：`IPageService`、`INavigationService`、`ISettingStore<AppSettings>`（ジェネリック型のため属性の走査対象外）、共通ライブラリのサービス（`IDialogService`、`IProgressDialogService`、`IWindowService`）を登録します。
- 属性による登録：アプリのアセンブリ内で `DIAttribute` を持つ型を走査し、`Services/DIAttributeRegistrar.cs` が登録します。属性の種別は型の厳密比較で判定します。未対応の属性、抽象型・オープンジェネリック・型の不整合、同じサービス型を別の実装型へ登録する競合は、起動時（ホスト構築時）に例外で検出します。手動登録との衝突は検査しません。

| 属性 | 登録内容 |
|---|---|
| `[DIPage<TView>]` | View/ViewModelをTransient登録し、`PageRegistration`（キャッシュ方式を含む）をSingleton登録する。ナビゲーション対象 |
| `[DIUserControl<TView>]` | View/ViewModelをTransient登録するだけ。ナビゲーション対象にならない |
| `[DIWindow<TWindow>]` / `[DIWindow<TInterface, TWindow>]` | ウィンドウをTransient登録する |
| `[DISingleton<TInterface>]` / `[DISingleton]` | Singleton登録する |

ページの寿命（DIスコープ）の扱いは [Navigation](Navigation.md) を参照してください。

## 起動と終了の流れ

起動方式は `Models/AppOptions.cs` の `AllowMultipleInstances` で切り替えます（既定は `false` の単一起動）。`true` にすると、以下の単一起動の制御（Mutex、パイプ、前面化補助）をすべて使わず、常に新しいプロセスを通常起動します。多重起動では複数のプロセスが同じ設定ファイルを読み書きし、各プロセスは終了時にメモリ上の設定全体を保存するため、後から終了したプロセスの内容が先のプロセスの変更を上書きします（排他制御はしません）。単一起動と多重起動のビルドが混在すると、単一起動のプロセスがあっても多重起動のビルドは起動します。

以下は単一起動（既定）の動作です。単一起動の判定は、Avaloniaの初期化より前の `Program.Main` で行います（`Utilities/SingleInstanceGuard.cs`）。「ユーザー単位の排他」と「GUIセッション単位の前面化IPC」の契約を分離して設計しています。

- **ユーザー単位の排他**：.NET 10 の `NamedWaitHandleOptions`（`CurrentUserOnly = true`, `CurrentSessionOnly = false`）と短い固定長ハッシュを用いた名前付きMutexを取得できた最初のプロセスだけが起動を続けます。既存インスタンスが保持している場合（`AlreadyRunning`）は前面化要求へ進みます。一方、`UnauthorizedAccessException` 等でユーザー単位排他自体を確立できない場合は、セッション単位へ縮小フォールバックせず、例外を捕捉しないで異常終了します（非0の終了コード）。アプリ独自のエラーダイアログは表示せず、前面化も要求しません。OSや.NETランタイムが通知を出すかどうかは保証しません。
- **GUIセッション単位の前面化IPC**：既に起動中の場合は、ユーザー名とGUIセッション識別子から生成した短い固定長ハッシュ名（macOSのUnixドメインソケット104バイト上限を回避する21文字）の名前付きパイプで先行プロセスへ前面化要求を送り、UIを作らずに終了します。Windowsでは `Process.SessionId`（WTSセッションID）、Linuxでは `XDG_SESSION_ID` → `WAYLAND_DISPLAY` → `DISPLAY` の優先順（未設定時はユーザー単位フォールバック）、macOSでは `macos-default`（通常の単一Aquaセッション前提。Fast User Switching等の同一ユーザー複数GUIセッション分離は未対応）を識別単位とし、POSIXの `getsid()` に依存しません。異常に長い `TMPDIR` や非ASCIIマルチバイトパスでUDS上限を超過する場合や、別GUIセッション等で接続できない場合は、クラッシュさせず診断ログを記録して要求を諦め終了します。
- **前面化補助**：要求を受けたプロセスは、最小化されていれば元の状態（通常・最大化）へ復元し、`Window.Activate()` を呼びます。Windowsでは、要求の送信前に二重起動側が `AllowSetForegroundWindow` で先行プロセスへ前面化の権限を委譲します（`Utilities/Platform/WindowsForegroundActivation.cs`）。Windows以外のOSではこの補助は何もしません（`Utilities/ForegroundActivation.cs`）。権限委譲は前面化を保証するものではなく、OS・表示サーバ（Wayland等）の制約により前面化できず通知にとどまる場合があります。パイプは現在のユーザーだけが接続でき、Mutexは最初のプロセスが終了すると解放されます。

`App.OnStartup`（`App.axaml.cs`）の処理順は次のとおりです。

1. 内蔵リソースを `LocalizationManager` へ登録し、`Languages` フォルダの外部言語パックを読み込みます（詳細は[Localization](Localization.md)を参照してください）。
2. 初期言語を `en-US` に統一します。
3. 共通ダイアログの既定文言を `LocalizationManager` 経由に差し替えます。
4. ホストを構築し、メインウィンドウの生成前に設定を読み込みます。利用者が対処できる原因で読み込めない場合は、通知して起動を中止します（詳細は[Settings](Settings.md)を参照してください）。
5. ホストを開始してメインウィンドウを表示します。前回の終了時の保存失敗の記録を読み、通知すべき事象があれば設定の読み込み結果とまとめて1つのダイアログで知らせます。

起動中の回復できない例外（ホストの構築・開始の失敗など）は捕捉せず、異常終了します。ホストはMicrosoft.Extensions.Hostingの標準構成で、構成ファイルの基準フォルダだけを実行ファイルの場所にします。`appsettings.json` は使わず、配置しません。

### 終了コード

| 状況 | 終了コード |
|---|---|
| 正常終了、二重起動側の終了 | 0 |
| 終了時の設定保存に失敗した | 1 |
| 起動を意図的に中止した（設定の読み込み失敗の通知後） | 1 |
| 回復できない例外 | .NETランタイムに従う（非0） |

### 通常終了

通常終了は、メインウィンドウの `Closing` だけで受けます（`App.AttachShutdown`）。ウィンドウの×、Alt+F4、メニューの閉じる、`TryShutdown()` が該当します。閉じる操作をいったん取り消し、`ShutdownCoordinator.RunAsync` が次の順に処理してから、終了コードを指定して終了します。

1. アプリ固有の確認と非同期処理（`ShellViewModel.OnWindowClosingAsync`）。`false` を返すと終了を取り消し、通常の状態へ戻ります。
2. 設定の保存。失敗しても終了は続け、失敗を記録して次回起動時に通知し、終了コードを1にします（[Settings](Settings.md)）。記録にも失敗した場合は、両方の例外をまとめて伝播します。
3. ホストの停止（`StopAsync`）と破棄（`Dispose`）。

処理中の再度の閉じる操作は無視します。停止などの例外は捕捉せず伝播します。ホストの破棄は `finally` で行います。

### 派生アプリで注意すること

- 終了の確認、非同期の後処理、進捗表示は `ShellViewModel.OnWindowClosingAsync` に実装します。呼び出し時点でメインウィンドウは開いています。
- アプリ内から終了するときは、メインウィンドウの `Close()` か lifetime の `TryShutdown()` を使います。`Shutdown()` は終了確認が不要な意図的な強制終了用で、確認・設定の保存・ホストの停止を行いません。
- `TryShutdown()` では、終了を取り消しても、所有者を指定していないメイン以外のウィンドウは先に閉じられることがあります。必要な場合は派生アプリで設計してください。現在のQBTemplateに該当するウィンドウはありません。
- OSの終了（`OSShutdown`）、強制終了、プロセスの停止、電源断では、後始末と設定の保存を保証しません。
- **既知の制限**：Windowsのログオフは通常終了と同じ要求として届くため、終了確認などの処理によってログオフが中断される可能性があります。

## 関連文書

- [Navigation](Navigation.md)：ページ遷移とページの寿命
- [Localization](Localization.md)：内蔵言語・外部言語パック・動的言語切り替え
- [Settings](Settings.md)：設定の保存、異常時の処理、バックアップ
