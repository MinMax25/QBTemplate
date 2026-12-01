# ローカライズ

更新者：ClaudeC
最終更新日時：2026-12-01 12:55

内蔵言語、外部言語パック、動的な言語切り替えについて、QBTemplate（アプリ側）での使い方と確定した仕様を説明します。言語パックの検証規則やAPIなど、共通ライブラリ側の仕様は [libQBAvalonia の Localization](https://github.com/MinMax25/libQBAvalonia/blob/main/docs/Localization.md) を参照してください。全体構成は [Architecture](Architecture.md) を参照してください。

## 内蔵言語

内蔵言語は `en-US`（English）と `ja-JP`（日本語）で、翻訳は `Properties/Resources.resx`（既定）と `Resources.ja.resx` に持ちます。起動時に `LocalizationManager` へ `QBTemplate.Resources` グループとして登録します。

## キーの指定方法（M-2）

AXAMLでは、ローカライズキーを**完全修飾キー文字列**（`グループ名.キー名`）で直接指定します。

```xml
<TextBlock Text="{loc:Loc QBTemplate.Resources.Title_TextInput}" />
```

- 翻訳後の文言からキーを探す逆引きは行いません。同じ文言を持つ別キーがあっても、取り違えません。
- コードからは `LocalizationManager.Instance.Require(() => QBTemplate.Resources.Xxx)` で取得します。存在しないキーは `KeyNotFoundException` になります。
- AXAMLが指定するキーがすべてリソースに存在することは、`LocalizationKeyTests` が検証します。

## 外部言語パック

アプリを再ビルドせずに言語を追加できます。実行ファイルと同じ場所の `Languages` フォルダに、カルチャコードのフォルダを1つ作って配置します。

```text
Languages/
  de-DE/
    QBTemplate.Resources.resx   UIとメッセージの翻訳
    de.png                      国旗画像（任意）
    Manual/
      index.html                マニュアル（任意）
```

配置ルール（検証はライブラリが行う）：

- フォルダ名は実在するカルチャコードである必要があります。
- `.resx` が1つもないフォルダは、警告なしで無視します。
- 内蔵言語のコード（`en-US`、`ja-JP`。大文字小文字を区別しない）は使えません。内蔵の翻訳は置き換えられません。
- 翻訳データが0件のパック、不正な `.resx`（XML構文エラー、DTD、埋め込みオブジェクト、キー重複など）を含むパックは、パック全体を無効にします。一部だけ読み込むことはしません。
- 翻訳が足りないキーは、内蔵リソースの訳で補われます。
- 無効にしたパックがあっても、ほかのパックと内蔵言語は使え、起動は継続します。ファイルへの書き込みは行いません。

言語パックのサンプル（de-DE、es-ES、fr-FR、ko-KR、pt-BR、zh-CN、zh-TW）は `QBTemplate/LanguagePacks/` にあり、配布物には含まれません。正式にサポートする言語は内蔵の英語と日本語だけです。サンプルはAIで翻訳したもので、翻訳の品質と完全性は保証しません。不足している文言は英語で表示します。zh-TWにはマニュアルのサンプルもあります（画面の画像は現在の画面と一致しない場合があります）。使うときは `Languages` へ配置します。`Languages` 配下の `.resx`・`.html`・`.png` はコンパイルせず、出力先へそのままコピーします。

### 国旗画像とマニュアル

- 国旗画像：カルチャ名の地域コードを小文字にしたファイル名（`de-DE` なら `de.png`）。内蔵言語の画像は `Resources/Flags/`、外部言語パックの画像は `Languages/{カルチャ}/` から探します。同名がなければ、そのフォルダ内の最初の `.png` を使います。
- マニュアル：内蔵言語は `Resources/Document/Manual/{ja|en}/index.html`、外部言語パックは `Languages/{カルチャ}/Manual/index.html`。見つからなければ英語のマニュアルを開きます。

## 動的言語切り替え

設定画面の言語コンボボックスを変更すると、再起動なしで全画面に反映されます。

1. `SettingViewModel.SelectedLanguageCode` が `SettingService.Language` を更新します。空値（ComboBoxが選択の再構築中に書き込むもの）は反映せず、選択を現在の言語へ戻します。
2. `SettingService.OnLanguageChanged` が `ApplyLanguage` を呼びます。
3. `ApplyLanguage` は、`Resources.Culture` とスレッドのカルチャを設定したうえで、`LocalizationManager.SetCulture` を呼びます。
4. `SetCulture` が `PropertyChanged` を通知し、`{loc:Loc}` でBindingしている全要素が再評価されます。

通知はBindingを同期的に再評価させるため、各カルチャの設定は通知より前に完了させます（`ApplyLanguage` の処理順です）。

言語コンボボックスは、内蔵言語と言語パックをグループ見出し付きで並べます。

## 起動時の言語の扱い（M-2・M-4）

- 設定を読み込む前は、OSのUI言語に依存しないよう、言語を `en-US` に統一します。読み込みの失敗通知も英語で表示されます。
- 設定の読み込みに成功したら、保存済みの言語を適用します。
- 保存済みの言語コードが次のいずれかの場合は、**言語だけ**を `en-US` へ戻し、ほかの設定は維持して通知します。
  - カルチャ名として不正（`InvalidLanguage`）
  - 有効なコードだが、アプリで利用できない（`UnavailableLanguage`。存在しない言語、無効にした外部言語パックなど）
- 戻した原因が、無効にした外部言語パックと同じフォルダ名なら、「パックを無効にした」旨のメッセージで1回だけ伝えます。
- 無効にした外部言語パックの一覧（フォルダ名・問題のパス・原因）は、起動を継続した旨とともに通知します。

通知の内容（`NoticeContent`：本文とパス項目）は `StartupNotice` が組み立てます。複数の事象は1つのダイアログにまとめます。設定ファイルの異常との関係は [Settings](Settings.md) を参照してください。

## 画面の固定文字列

利用者向けの文言は `Resources.resx`／`Resources.ja.resx` に置き、AXAMLでは `{loc:Loc}`、ViewModelでは `LocalizationManager` で参照します。

- 保存する値と表示名を分けます。アクセントカラーは名前（例：`Teal`）を保存し、表示名だけを `Setting_Color_<名前>` で翻訳します。色を追加するときは両言語のリソースにも追加します。
- Aboutのタイトル、ライセンス見出し、版表記は、ウィンドウを開いた時点の言語で表示します。
- TextBoxのクリアボタンの文言は、`App.RegisterDialogTexts` が `Title_Command_Clear` を返します。表示中のボタンも言語の切り替えに追従します。
- サンプルデータ（`Item n`、`Group A` など）、数字、部品名（`ComboBox`）は翻訳対象外です。

## 通知のパス表示

パスは本文へ埋め込まず、`libQBAvalonia` の `PathItems` に見出し付きで渡します。長いパスは途中を省略して表示し、ツールチップで全体を確認できます。見出しは `Notice_Path_*` のリソースです。

引数の内容を変えたメッセージはキー名も変えます。古いキーを持つ言語パックは、そのキーが使われず、内蔵の英語が表示されます（書式の例外になりません）。

## 翻訳の検査と作業支援

`tools/localization/localization.py`（Python 3、標準ライブラリのみ）を使います。アプリのビルドと実行にPythonは必要ありません。リポジトリのルートで実行します。

```sh
python tools/localization/localization.py check
python tools/localization/localization.py check --packs
python tools/localization/localization.py candidates
python tools/localization/localization.py add-missing de-DE --dry-run
```

| コマンド | 内容 | 終了コード |
|---|---|---|
| `check` | 英語と日本語のキー、プレースホルダー、重複、空の値、波括弧の誤りを確認する（英語の値も対象）。CIはLinuxのジョブで実行する | 一致0、不一致1、入力の誤り2 |
| `check --packs` | 言語パックも確認する。英語にないキーやプレースホルダーの違いは不一致、不足キーは報告だけ（`--require-complete` で不一致） | 同上 |
| `candidates` | AXAMLとC#に直接書かれた文字列の候補を報告する。サンプルデータや部品名も含み、網羅は保証しない | 0 |
| `add-missing <カルチャ>` | 不足キーを英語の文言で追加する。既存の訳は変更せず、英語にないキーは報告だけで削除しない。`--dry-run` は書き込まない | 0、入力の誤り2 |

検査の限界：すべての値を書式文字列とみなします。確認するのは書式項目の番号の集合と波括弧の対応だけで、桁揃えや書式指定の内容は確認しません。波括弧そのものを表示する値は `{{`、`}}` と書きます。書式化せずに表示する値で波括弧を使うと二重のまま表示されるため、必要になった場合はツールの扱いを見直してください（現在、そのような値はありません）。

キーを追加・変更したときは、英語と日本語を更新して `check` を実行します。引数の内容を変える場合はキー名も変えます。

## テスト

`LocalizationKeyTests`（キー解決・動的切り替え）、`LanguagePackValidationTests`（言語パックの検証）、`LanguageSelectorBindingTests`（言語コンボボックス）、`StartupNoticeTests`（通知の本文とパス項目）、`FixedTextLocalizationTests`（固定文字列の日英切り替え）があります。
