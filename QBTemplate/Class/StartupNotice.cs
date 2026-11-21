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

        // 読み込みの結果として通知すべき内容。通知不要ならnull
        public static string FromReport(string filePath, SettingLoadReport report)
        {
            var messages = new List<string>();

            if (report.IsFileInvalid)
            {
                messages.Add(InvalidFile(filePath, report.BackupPath));
            }

            if (report.IsLanguageInvalid)
            {
                messages.Add(InvalidLanguage(report.InvalidLanguage));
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
