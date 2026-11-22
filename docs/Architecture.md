# QBTemplate アーキテクチャ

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
│   ├── Models/            設定・構成データ、ページ種別
│   ├── Services/          設定、通知、ナビゲーション、ページ管理、テーマ切り替え
│   ├── Styles/            スタイル・リソース辞書
│   ├── Utilities/         ユーティリティ
│   ├── ViewModels/        ViewModelと表示補助クラス
│   ├── Views/             View（ShellWindow、Page1〜Page5、About）
│   ├── Languages/         外部言語パックの配置先（実行時に読み込む）
│   ├── LanguagePacks/     言語パックのサンプル（配布物には含めない）
│   └── Resources/         アイコン、国旗、マニュアル、ライセンス
├── tests/libQBAvalonia.Tests/   テスト
└── docs/                  本ドキュメント
```

## 責務分担

| 領域 | QBTemplate（アプリ） | libQBAvalonia（共通ライブラリ） |
|---|---|---|
| DI属性 | 属性を走査してサービスを登録する（`App.ConfigureServices`） | 属性の定義（`Attributes/DIAttributes.cs`） |
| ナビゲーション | `NavigationService`、`PageService`、`PageRegistration` | `DIPage` 属性と `PageCacheMode` |
| 設定 | `AppSettings`、`SettingService`、通知文言（`StartupNotice`） | `ISettingStore<T>`、`TomlSettingStore<T>`、読み込み結果・例外 |
| ローカライズ | リソース（`Resources.resx`）、言語切り替えUI、通知文言 | `LocalizationManager`、`LocExtension`、言語パックの検証 |
| ダイアログ・ウィンドウ | 文言の差し替え（`RegisterDialogTexts`） | `DialogService`、`WindowService`、`GenericDialog`、Progress表示 |

ライブラリは「仕組み」と「異常を分類して伝えること」を担い、画面表示・通知文言・起動を継続するか中止するかの判断はアプリ側が担います。

## DI

DIコンテナはMicrosoft.Extensions.DependencyInjectionを使います。`App.ConfigureServices` が次の2通りで登録します。

- 手動登録：`IPageService`、`INavigationService`、`ISettingStore<AppSettings>`（ジェネリック型のため属性の走査対象外）、共通ライブラリのサービス（`IDialogService`、`IProgressDialogService`、`IWindowService`）を登録します。
- 属性による登録：アプリのアセンブリ内で `DIAttribute` を持つ型を走査して登録します。

| 属性 | 登録内容 |
|---|---|
| `[DIPage<TView>]` | View/ViewModelをTransient登録し、`PageRegistration`（キャッシュ方式を含む）をSingleton登録する。ナビゲーション対象 |
| `[DIUserControl<TView>]` | View/ViewModelをTransient登録するだけ。ナビゲーション対象にならない |
| `[DIWindow<TWindow>]` / `[DIWindow<TInterface, TWindow>]` | ウィンドウをTransient登録する |
| `[DISingleton<TInterface>]` / `[DISingleton]` | Singleton登録する |

ページの寿命（DIスコープ）の扱いは [Navigation](Navigation.md) を参照してください。

## 起動と終了の流れ

`App.OnStartup`（`App.axaml.cs`）の処理順は次のとおりです。

1. 内蔵リソースを `LocalizationManager` へ登録し、`Languages` フォルダの外部言語パックを読み込みます（詳細は[Localization](Localization.md)を参照してください）。
2. 初期言語を `en-US` に統一します。
3. 共通ダイアログの既定文言を `LocalizationManager` 経由に差し替えます。
4. Mutexで二重起動を検出します。既に起動中なら通知して終了します。
5. ホストを構築し、メインウィンドウの生成前に設定を読み込みます。読み込めない場合は通常起動を中止します（詳細は[Settings](Settings.md)を参照してください）。
6. ホストを開始してメインウィンドウを表示し、通知すべき事象があればダイアログで知らせます。

終了時（`App.OnExit`）は設定を保存します。保存に失敗しても終了は止めず、失敗を通知します。

## 関連文書

- [Navigation](Navigation.md)：ページ遷移とページの寿命
- [Localization](Localization.md)：内蔵言語・外部言語パック・動的言語切り替え
- [Settings](Settings.md)：設定の保存、異常時の処理、バックアップ
