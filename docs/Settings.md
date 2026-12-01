# 設定

更新者：ClaudeC
最終更新日時：2026-12-01 11:19

設定の保存先、保存形式（TOML）、異常時の処理、バックアップについて、QBTemplate（アプリ側）での扱いと確定した仕様（M-3）を説明します。ストアそのものの仕様は [libQBAvalonia の Settings](https://github.com/MinMax25/libQBAvalonia/blob/main/docs/Settings.md) を参照してください。全体構成は [Architecture](Architecture.md) を参照してください。

## 保存先と内容

保存先は `%APPDATA%\QBTemplate\Setting.toml`（`App.SettingFilePath`。フォルダ名はアセンブリ名）。実行ディレクトリではなく、ユーザーが通常書き込める場所にしています。ファイルは存在しなくてもよく、保存時にフォルダごと作成されます。

`AppSettings` が保存内容そのもので、現在の項目は次の4つです。

| 項目 | 型 | 既定値 |
|---|---|---|
| `BaseTheme` | `BaseTheme`（`Dark` / `Light`） | `Dark` |
| `ThemeColor` | 文字列 | `Steel` |
| `Language` | カルチャコード | `en-US` |
| `StartUpPage` | `Pages` | `TextInput` |

enumはTOML上で名前の文字列として保存する（例：`BaseTheme = "Dark"`）。読み込みでは、定義済みの名前だけを受け付け、数値文字列や未定義の名前は不正な内容として扱います。

`Setting.toml` や認証情報はコミットしません。`.gitignore` にも登録済みです。

起動ページは Settings の「起動ページ」で選びます。終了時に StartUpPage の識別子を保存し、次回起動時に対応するViewModelへ遷移します。選択肢は7つのデモページと Settings です。今回の画面再編では旧ページ識別子の移行を扱いません。

## 責務

- `AppSettings`：保存される値だけを持ちます。
- `SettingService`：現在の設定値の保持、テーマ・言語の適用、読み込み結果の `SettingLoadReport` への変換を担当します。
- `TomlSettingStore<AppSettings>`：ファイルの読み書き（共通ライブラリ）。DIには `App.ConfigureServices` で手動登録します。
- `StartupNotice`：異常の通知文言とダイアログを担当します。

## 読み込み（起動時）

設定の読み込みは、メインウィンドウの生成前に `App` が `ISettingService.Load()` を呼んで行います。結果は次のとおりです。

| 状況 | ストアの結果 | 起動 | 通知 |
|---|---|---|---|
| ファイルなし（初回起動など） | `FileNotFound` | 既定値で継続 | なし |
| 正常 | `Loaded` | 継続 | なし |
| 内容が不正（TOML構文エラー、型・enum値の不一致、不正なUTF-8） | `Invalid` | 既定値で継続。**原本をバックアップ** | あり（バックアップ先を含む） |
| 読み取りのアクセス拒否 | 例外（`SettingReadException`） | **中止**（終了コード1） | あり（対象・原因・対処） |
| バックアップ時のアクセス拒否 | 例外（`SettingBackupException`） | **中止**（終了コード1） | あり（対象・原因・対処） |
| 上記以外の読み取り・バックアップの失敗、予期しない例外 | 例外 | **異常終了** | アプリ独自の通知なし |

起動を中止する場合は、ホストを破棄して設定を保護します。終了時に保存（上書き）されないようにし、エラーダイアログだけを表示して、閉じると終了します。

通知するのは、利用者に具体的な対処を示せる原因だけです（`StartupNotice.IsUserCorrectable`。現在はアクセス拒否）。I/Oエラーは原因を特定できないため、例外の型だけを根拠に捕捉しません。例外の技術詳細は診断ログ（`Trace`）へ出力します。

言語コードだけが不正な場合の扱いは [Localization](Localization.md) を参照してください。

## バックアップ

内容が不正だったときは、既定値で起動する前に原本のバイト列をそのままバックアップします。

- ファイル名：`Setting.toml.{yyyyMMdd-HHmmss}.bak`（同じ場所）です。
- 名前が衝突した場合は `-2`、`-3` ... と連番を付けます。既存のバックアップは上書きしません。
- 連番を100回試しても空きがない、または書き込めない場合は `SettingBackupException` とし、既定値では起動しません。

## 保存（終了時）

通常終了の処理（`ShutdownCoordinator`）で `ISettingService.Save()` を呼びます。OSの終了や強制終了では保存を保証しません（[Architecture](Architecture.md)）。

- 設定の読み込みが完了していない場合は保存しません。既定値で原本を上書きしないためです。
- 一時ファイルへ書き切ってから置き換えるため、保存に失敗しても既存の設定ファイルは保存前の内容のまま残ります。
- 保存に失敗した場合は `SettingSaveException` となり、アプリは終了を止めずに、診断ログ（`Trace`）へ記録して終了コード1で終了します。ダイアログは表示しません。

## テスト

`TomlSettingStoreTests`（ストア）、`SettingServiceTests`（読み込み・言語の戻し・保存）、`StartupNoticeTests`（通知文言）があります。
