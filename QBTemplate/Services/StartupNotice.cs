using System.Globalization;
using Avalonia.Controls;
using Avalonia.Threading;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Models;

namespace QBTemplate.Services;

public static class StartupNotice
{
    #region Dialog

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

    // 利用者が通知を閉じた場合（OK、×、Escなど）だけ処理する。
    // 本体の終了に伴って閉じる場合は、閉じる理由が異なるため処理しない
    public static void WhenClosedByUser(Window dialog, Action action)
    {
        var reason = WindowCloseReason.Undefined;
        dialog.Closing += (_, e) => reason = e.CloseReason;
        dialog.Closed += (_, _) =>
        {
            if (reason == WindowCloseReason.WindowClosing)
            {
                action();
            }
        };
    }

    #endregion

    #region Message

    public static string InvalidFile(string filePath, string backupPath)
    {
        return Format(() => QBTemplate.Resources.Setting_Notice_FileInvalid, filePath, backupPath);
    }

    public static string InvalidLanguage(string languageCode)
    {
        return Format(() => QBTemplate.Resources.Setting_Notice_LanguageInvalid, languageCode);
    }

    public static string UnavailableLanguage(string languageCode)
    {
        return Format(() => QBTemplate.Resources.Language_Notice_LanguageUnavailable, languageCode);
    }

    public static string DisabledPackLanguage(string languageCode)
    {
        return Format(() => QBTemplate.Resources.Language_Notice_LanguagePackDisabled, languageCode);
    }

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

        return Combine([.. messages]);
    }

    // nullを除いて空行で区切る。何もなければnull
    public static string Combine(params string[] messages)
    {
        var present = messages.Where(m => m != null).ToList();
        return present.Count == 0 ? null : string.Join(Environment.NewLine + Environment.NewLine, present);
    }

    // 前回の終了時の保存失敗の記録を伝える文言。記録がなければnull
    public static string FromShutdownError(string recordPath, ShutdownErrorReport report)
    {
        if (report == null)
        {
            return null;
        }

        if (report.Record is { } record)
        {
            var occurredAt = record.OccurredAt.ToLocalTime().ToString("G", CultureInfo.CurrentCulture);
            return Format(() => QBTemplate.Resources.Setting_Notice_PreviousSaveFailed, occurredAt, record.FilePath, record.Reason);
        }

        return report.BackupPath != null
            ? Format(() => QBTemplate.Resources.Setting_Notice_SaveRecordInvalid, recordPath, report.BackupPath)
            : Format(() => QBTemplate.Resources.Setting_Notice_SaveRecordIncomplete, recordPath);
    }

    // 利用者に具体的な対処を示せる原因かどうか。示せない原因は捕捉せず伝播させる。
    // 現在は権限の拒否だけが該当する。I/Oエラーは原因を特定できないため、型だけでは対象にしない
    public static bool IsUserCorrectable(SettingStoreException exception)
    {
        return exception is SettingReadException or SettingBackupException
            && exception.InnerException is UnauthorizedAccessException;
    }

    // IsUserCorrectable が true の例外について、対象・原因・対処を伝える文言を返す
    public static string LoadFailure(SettingStoreException exception)
    {
        return exception is SettingBackupException
            ? Format(() => QBTemplate.Resources.Setting_Error_BackupAccessDenied, exception.FilePath)
            : Format(() => QBTemplate.Resources.Setting_Error_ReadAccessDenied, exception.FilePath);
    }

    private static string Format(System.Linq.Expressions.Expression<Func<string>> resource, params object[] args)
    {
        var template = LocalizationManager.Instance.Require(resource);
        return string.Format(CultureInfo.CurrentCulture, template, args);
    }

    #endregion
}
