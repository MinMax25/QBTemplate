# QBTemplate 概要

更新者：Codex
最終更新日時：2026-12-03 14:33

## QBTemplateとは

QBTemplateは、QBシリーズの新しいC# / Avaloniaアプリケーションを始めるための雛形です。WPF版QBTemplateのMVVM・DIの考え方を引き継ぎつつ、AvaloniaのFluentテーマでViewを構成します。共通UI機能は[libQBAvalonia](https://github.com/MinMax25/libQBAvalonia) 2.0.0のNuGetパッケージを参照します。

雛形を別プロジェクトへ複写する際のルールは[ルートREADME](../README.md)に記載しています。ここでは、実装済みの機能と責務を俯瞰します。

## 現行環境と依存関係

| 項目 | 現行構成 |
|---|---|
| Target Framework | `net10.0` |
| UI | Avalonia 12.2.1（Desktop / Fluentテーマ） |
| MVVM | CommunityToolkit.Mvvm 8.4.2 |
| DI・ホスト | Microsoft.Extensions.Hosting 11.0.0 |
| 共通ライブラリ | `libQBAvalonia` 2.0.0（NuGet PackageReference） |
| その他 | Avalonia.Controls.DataGrid 12.1.2、Xaml.Behaviors.Avalonia 12.2.0 |

上記は`QBTemplate.csproj`に記載された値であり、各移植先プロジェクトの技術選定を強制するものではありません。ビルドとリポジトリ配置は[READMEの「開発環境の準備」](../README.md#開発環境の準備)を参照してください。

## 主な機能

| 領域 | QBTemplateに含まれるもの | 詳細 |
|---|---|---|
| 起動とホスト | Avalonia初期化、DI構築、単一起動の制御、終了処理 | [Architecture](Architecture.md) |
| DIとページ | 属性によるView/ViewModelの登録、ページ単位のDIスコープ | [Architecture](Architecture.md)、[Navigation](Navigation.md) |
| 画面遷移 | サイドバーによる切り替え、キャッシュするページと再生成するページ | [Navigation](Navigation.md) |
| 設定UI | 起動ページ・テーマ・アクセントカラー・言語の設定 | [Settings](Settings.md)、[Localization](Localization.md) |
| 設定保存 | TOML、破損ファイルのバックアップ、アクセス拒否時の起動中止、保存失敗の記録と次回起動時の通知 | [Settings](Settings.md) |
| ローカライズ | 内蔵`en-US` / `ja-JP`、外部RESXパック、動的な言語切り替え | [Localization](Localization.md) |
| ダイアログ | libQBAvaloniaの共通ダイアログを利用し、アプリ側で通知文言を用意 | [Architecture](Architecture.md)、[libQBAvalonia概要](https://github.com/MinMax25/libQBAvalonia/blob/main/docs/Overview.md) |
| サンプルView | 用途別の7つのデモページ、設定画面、About画面 | [Navigation](Navigation.md) |
| 検証 | ページ寿命、キー解決、設定処理、言語パック検証、Bindingなどの自動テスト | [Navigation](Navigation.md)、[Localization](Localization.md)、[Settings](Settings.md) |

## サンプルの参照先

Views/ と ViewModels/ にページ名で対応する実装があります。Text Input、Selection、Buttons、Collections、Layout は Avalonia のコントロールと CommunityToolkit.Mvvm の状態通知・コマンド・入力検証を使います。

Dialogs は libQBAvalonia の IDialogService、GenericDialogOptions、ThreeButtonDialogOptions を使います。未保存の変更のサンプルでは First を保存、Second を保存しない、Third をキャンセルとして表示します。Esc と × も Third を返します。サンプルはライブラリ標準の警告Geometryを使います。カスタムダイアログでは `Icon` にアプリ側のGeometryを指定でき、`IconColor` で色を設定できます。`Icon = null` では表示を省略します。Progress の Overlay と Modal は IProgressDialogService.RunAsync、ProgressOptions、ProgressUpdate を使用します。

## リポジトリ間の役割

- **libQBAvalonia**：DI属性の定義、Dialog / Window / Progress等の共通サービス、UndoRedo、ローカライズ基盤、TOMLストア、Binding支援などを提供します。
- **QBTemplate**：アプリのComposition Root、属性スキャンとDI登録、画面遷移・ページ寿命、設定モデルと保存先、言語選択UI、通知文言と起動継続の判断を担当します。

共通ライブラリが提供する機能を、QBTemplateがすべて画面上でデモしているとは限りません。公開型の索引は[libQBAvalonia ClassReference](https://github.com/MinMax25/libQBAvalonia/blob/main/docs/ClassReference.md)を参照してください。

## テンプレートとして使う際の注意

- 雛形の複写先は明示的に指定します。QBTemplateのGit履歴は引き継がず、新しいプロジェクトで独立させます。
- フォルダ・ソリューション・アセンブリ・リソース・コード等の識別子を新しいプロジェクト名へ揃えます。
- 用途別の7つのデモページのサンプル表示や設定項目は、移植先アプリの要件に合わせて扱います。未確定の新機能を雛形に推測で追加しません。
- `libQBAvalonia` 2.0.0はNuGetから復元し、新しいプロジェクトにもPackageReferenceを引き継ぎます。

詳しい複写・名称変更・Git初期化手順は[README](../README.md)を参照してください。

## デスクトップでの確認項目

- サイドバーから全ページを開き、Text Input・Selection・Buttons の入力や操作結果（ClearableTextBox、ComboBoxHelper、FlyoutColorPicker を含む）が他ページから戻っても残ることを確認します。Dialogs は再表示時に結果欄が初期化されます。
- Collections では行の編集・列ヘッダーのソート・フィルター（クリア操作を含む）・グループの開閉、および DataGridStatusBar の件数表示を確認します。Layout ではスプリッターのドラッグとスクロールを確認します。
- Dialogs ではネイティブのファイル・フォルダー選択と各メッセージを試します。未保存の変更は3つのボタン、Enter、Esc、ウィンドウの×で結果を確認します。
- Progress ではインライン・Overlay・Modal の完了とキャンセルを確認します。
- Settings で起動ページを変更してアプリを終了・再起動し、選択先に遷移することを確認します。日本語と英語の切り替え後にタイトル・操作結果の表示を確認します。
- ヘルプの About でアプリ名・バージョンと英語のライセンス用プレースホルダーを確認します。

## テスト 4 層モデルと 3 OS 対応方針

`QBTemplate` は Windows x64・Linux x64・macOS ARM64 のデスクトップ 3 OS に対応可能な開発基盤として構成しています（単一 `net10.0` Desktop 構成）。検証は次の 4 層で責務を分離します。

| 層 | 対象 | 保証範囲と限界 |
|---|---|---|
| 第 1 層（単体・統合テスト） | 設定永続化、DI 属性登録、単一起動契約、言語パック検証、ローカライズ解決、I/O 境界 | ロジックと境界契約を自動検証 |
| 第 2 層（Headless UI テスト） | 実コントロール操作、Binding エラー 0 件監視、ページ寿命、ダイアログ連携 | UI ツリーと Binding を自動検証（実描画・OS ウィンドウ管理は対象外） |
| 第 3 層（実機 GUI スモーク） | 起動・終了、OS 標準ダイアログ、外部起動、再起動永続化、二重起動前面化、DPI・フォント・IME | 対象 OS 実機で [RealMachineTestTemplate](RealMachineTestTemplate.md) に従って記録 |
| 第 4 層（外部連携テスト） | 外部アプリ・実ハードウェア機器・外部サービス | 製品要件に応じて個別定義 |

CI や Headless テストの合格は、第 3 層の実機 GUI 動作や未検証 OS／CPU／表示サーバ（X11／Wayland 等）の動作保証を意味しません。

## 関連文書

- [Architecture](Architecture.md)：構成、DI、起動と終了
- [Navigation](Navigation.md)：ページ遷移とVisual Treeキャッシュ
- [Localization](Localization.md)：内蔵・外部言語と動的切り替え
- [Settings](Settings.md)：TOML設定と異常処理
- [RealMachineTestTemplate](RealMachineTestTemplate.md)：実機 GUI スモークおよび外部連携テスト記録テンプレート
