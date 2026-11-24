# ローカライズ

更新者：Codex
最終更新日時：2026-11-24 11:15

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

言語パックのサンプル（de-DE、es-ES、fr-FR、ko-KR、pt-BR、zh-CN、zh-TW）は `QBTemplate/LanguagePacks/` にあり、配布物には含まれません。使うときは `Languages` へ配置します。`Languages` 配下の `.resx`・`.html`・`.png` はコンパイルせず、出力先へそのままコピーします。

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

通知の文言は `StartupNotice` が組み立てます。複数の事象は1つのダイアログにまとめます。設定ファイルの異常との関係は [Settings](Settings.md) を参照してください。

## テスト

`LocalizationKeyTests`（キー解決・動的切り替え）、`LanguagePackValidationTests`（言語パックの検証）、`LanguageSelectorBindingTests`（言語コンボボックス）、`StartupNoticeTests`（通知文言）があります。
