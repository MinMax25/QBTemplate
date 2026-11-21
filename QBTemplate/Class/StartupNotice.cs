using System.Diagnostics;
using System.Globalization;
using Avalonia.Threading;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Class.Services;

namespace QBTemplate.Class
{
    // 起動・終了時にメインウィンドウなしで表示する通知(設定ファイル関連)の文言とダイアログ。
    // 二重起動の通知と同じく、オーナーなしで表示できる共通ダイアログ(GenericDialog)を使う。
    // Avaloniaのウィンドウ操作はUIスレッドで行うこと
    public static class StartupNotice
    {
        #region Dialog

        // OKボタンだけの通知ダイアログを作る。閉じる操作はViewModelの完了通知で受ける
        public static GenericDialog CreateDialog(string title, string message, DialogType type)
        {
            var options = GenericDialogOptions.Create(type, message, title);

            var vm = new GenericDialogViewModel
            {
                Title = options.Title,
                Message = options.Message,
                IconKind = options.IconKind,
                IconColor = options.IconColor,
                ShowCancel = false
            };

            var dialog = new GenericDialog { DataContext = vm };
            vm.CompletionSource.Task.ContinueWith(_ => Dispatcher.UIThread.Post(dialog.Close));
            return dialog;
        }

        // ダイアログが閉じられるまで、UIスレッドのメッセージ処理を続けたまま待つ。
        // アプリ終了処理(Exitイベント)のように、非同期に待てない場面で使う
        public static void ShowAndWait(GenericDialog dialog)
        {
            var frame = new DispatcherFrame();
            dialog.Closed += (_, _) => frame.Continue = false;
            dialog.Show();
            Dispatcher.UIThread.PushFrame(frame);
        }

        // ShowAndWaitの失敗でアプリ終了処理を止めないための版。ダイアログを表示できなかった場合は
        // トレースへ残し、falseを返す(終了処理は継続させる)
        public static bool TryShowAndWait(GenericDialog dialog)
        {
            try
            {
                ShowAndWait(dialog);
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceError($"Failed to show the notice dialog: {ex}");
                return false;
            }
        }

        #endregion

        #region Message

        // 内容が不正だったため既定設定で起動した旨(バックアップ先を含む)
        public static string InvalidFile(string filePath, string backupPath)
        {
            return Format(() => QBTemplate.Resources.Setting_Notice_FileInvalid, filePath, backupPath);
        }

        // 言語設定だけが不正だったため、en-USへ戻した旨
        public static string InvalidLanguage(string languageCode)
        {
            return Format(() => QBTemplate.Resources.Setting_Notice_LanguageInvalid, languageCode);
        }

        // 利用できない言語(存在しない言語など)のため、en-USへ戻した旨
        public static string UnavailableLanguage(string languageCode)
        {
            return Format(() => QBTemplate.Resources.Language_Notice_LanguageUnavailable, languageCode);
        }

        // 保存済みの言語を提供する外部言語パックを無効化したため、en-USへ戻した旨
        public static string DisabledPackLanguage(string languageCode)
        {
            return Format(() => QBTemplate.Resources.Language_Notice_LanguagePackDisabled, languageCode);
        }

        // 無効化した外部言語パックの一覧(言語フォルダ・問題のあるパス・原因)。起動は継続した旨を含む
        public static string PackErrors(IReadOnlyList<LanguagePackError> errors)
        {
            var lines = new List<string> { LocalizationManager.Instance.Require(() => QBTemplate.Resources.Language_Notice_PackErrors) };

            foreach (var error in errors)
            {
                lines.Add(string.Empty);
                lines.Add(Format(() => QBTemplate.Resources.Language_Notice_PackErrorItem, error.FolderName, error.Path, error.Reason));
            }

            return string.Join(Environment.NewLine, lines);
        }

        // 読み込みの結果として通知すべき内容。通知不要ならnull。
        // 複数の事象は1つの通知にまとめる。言語のフォールバック理由が無効化した外部言語パックと
        // 同じ場合は、原因を誤解させないよう「パックの無効化」の文言で1回だけ伝える
        public static string FromReport(string filePath, SettingLoadReport report)
        {
            var messages = new List<string>();

            if (report.IsFileInvalid)
            {
                messages.Add(InvalidFile(filePath, report.BackupPath));
            }

            var fallbackCode = report.InvalidLanguage ?? report.UnavailableLanguage;
            if (fallbackCode != null)
            {
                var isDisabledPack = report.HasPackErrors
                    && report.PackErrors.Any(e => string.Equals(e.FolderName, fallbackCode, StringComparison.OrdinalIgnoreCase));

                messages.Add(isDisabledPack ? DisabledPackLanguage(fallbackCode)
                    : report.IsLanguageInvalid ? InvalidLanguage(fallbackCode)
                    : UnavailableLanguage(fallbackCode));
            }

            if (report.HasPackErrors)
            {
                messages.Add(PackErrors(report.PackErrors));
            }

            return messages.Count == 0 ? null : string.Join(Environment.NewLine + Environment.NewLine, messages);
        }

        // 起動を中止する失敗(読み取り不能・バックアップ失敗)の通知
        // 予期しない例外(SettingStoreException以外)は、読み込めなかった扱いで通知する
        public static string StartupFailure(Exception exception, string filePath)
        {
            return exception switch
            {
                SettingBackupException backup => Format(() => QBTemplate.Resources.Setting_Error_BackupFailed, backup.FilePath, Reason(backup)),
                SettingStoreException store => Format(() => QBTemplate.Resources.Setting_Error_ReadFailed, store.FilePath, Reason(store)),
                _ => Format(() => QBTemplate.Resources.Setting_Error_ReadFailed, filePath, Reason(exception)),
            };
        }

        public static string SaveFailure(SettingSaveException exception)
        {
            return Format(() => QBTemplate.Resources.Setting_Error_SaveFailed, exception.FilePath, Reason(exception));
        }

        private static string Reason(Exception exception)
        {
            return exception.InnerException?.Message ?? exception.Message;
        }

        private static string Format(System.Linq.Expressions.Expression<Func<string>> resource, params object[] args)
        {
            var template = LocalizationManager.Instance.Require(resource);
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }

        #endregion
    }
}
