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

    public static GenericDialog CreateDialog(string title, NoticeContent content, DialogType type)
    {
        var options = GenericDialogOptions.Create(type, content.Message, title);

        var vm = new GenericDialogViewModel
        {
            Title = options.Title,
            Message = options.Message,
            IconKind = options.IconKind,
            IconColor = options.IconColor,
            PathItems = content.Paths,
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

    public static NoticeContent InvalidFile(string filePath, string backupPath)
    {
        return new NoticeContent(
            Text(() => QBTemplate.Resources.Setting_Notice_FileInvalidStarted),
            [
                PathItem(() => QBTemplate.Resources.Notice_Path_SettingFile, filePath),
                PathItem(() => QBTemplate.Resources.Notice_Path_SettingBackup, backupPath),
            ]);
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

    public static NoticeContent PackErrors(IReadOnlyList<LanguagePackError> errors)
    {
        var lines = new List<string> { Text(() => QBTemplate.Resources.Language_Notice_PackErrors) };
        var paths = new List<DialogPathItem>();

        foreach (var error in errors)
        {
            lines.Add(string.Empty);
            lines.Add(Format(() => QBTemplate.Resources.Language_Notice_PackErrorDetail, error.FolderName, error.Reason));
            paths.Add(new DialogPathItem(Format(() => QBTemplate.Resources.Notice_Path_LanguagePack, error.FolderName), error.Path));
        }

        return new NoticeContent(string.Join(Environment.NewLine, lines), paths);
    }

    public static NoticeContent FromReport(string filePath, SettingLoadReport report)
    {
        var notices = new List<NoticeContent>();

        if (report.IsFileInvalid)
        {
            notices.Add(InvalidFile(filePath, report.BackupPath));
        }

        var fallbackCode = report.InvalidLanguage ?? report.UnavailableLanguage;
        if (fallbackCode != null)
        {
            var isDisabledPack = report.HasPackErrors
                && report.PackErrors.Any(e => string.Equals(e.FolderName, fallbackCode, StringComparison.OrdinalIgnoreCase));

            var message = isDisabledPack ? DisabledPackLanguage(fallbackCode)
                : report.IsLanguageInvalid ? InvalidLanguage(fallbackCode)
                : UnavailableLanguage(fallbackCode);
            notices.Add(new NoticeContent(message, []));
        }

        if (report.HasPackErrors)
        {
            notices.Add(PackErrors(report.PackErrors));
        }

        return Combine([.. notices]);
    }

    // nullを除き、本文は空行で区切り、パス項目は順に並べる。何もなければnull
    public static NoticeContent Combine(params NoticeContent[] notices)
    {
        var present = notices.Where(n => n != null).ToList();
        return present.Count == 0
            ? null
            : new NoticeContent(
                string.Join(Environment.NewLine + Environment.NewLine, present.Select(n => n.Message)),
                present.SelectMany(n => n.Paths).ToList());
    }

    // 前回の終了時の保存失敗の記録を伝える内容。記録がなければnull
    public static NoticeContent FromShutdownError(string recordPath, ShutdownErrorReport report)
    {
        if (report == null)
        {
            return null;
        }

        if (report.Record is { } record)
        {
            var occurredAt = record.OccurredAt.ToLocalTime().ToString("G", CultureInfo.CurrentCulture);
            return new NoticeContent(
                Format(() => QBTemplate.Resources.Setting_Notice_LastSaveFailed, occurredAt, record.Reason),
                [PathItem(() => QBTemplate.Resources.Notice_Path_SettingFile, record.FilePath)]);
        }

        var paths = new List<DialogPathItem> { PathItem(() => QBTemplate.Resources.Notice_Path_SaveRecord, recordPath) };
        if (report.BackupPath != null)
        {
            paths.Add(PathItem(() => QBTemplate.Resources.Notice_Path_SaveRecordBackup, report.BackupPath));
        }

        return new NoticeContent(Text(() => QBTemplate.Resources.Setting_Notice_SaveRecordUnreadable), paths);
    }

    // 利用者に具体的な対処を示せる原因かどうか。示せない原因は捕捉せず伝播させる。
    // 現在は権限の拒否だけが該当する。I/Oエラーは原因を特定できないため、型だけでは対象にしない
    public static bool IsUserCorrectable(SettingStoreException exception)
    {
        return exception is SettingReadException or SettingBackupException
            && exception.InnerException is UnauthorizedAccessException;
    }

    // IsUserCorrectable が true の例外について、対象・原因・対処を伝える内容を返す
    public static NoticeContent LoadFailure(SettingStoreException exception)
    {
        var message = exception is SettingBackupException
            ? Text(() => QBTemplate.Resources.Setting_Error_BackupDenied)
            : Text(() => QBTemplate.Resources.Setting_Error_ReadDenied);
        return new NoticeContent(message, [PathItem(() => QBTemplate.Resources.Notice_Path_SettingFile, exception.FilePath)]);
    }

    private static DialogPathItem PathItem(System.Linq.Expressions.Expression<Func<string>> label, string path)
    {
        return new DialogPathItem(Text(label), path);
    }

    private static string Text(System.Linq.Expressions.Expression<Func<string>> resource)
    {
        return LocalizationManager.Instance.Require(resource);
    }

    private static string Format(System.Linq.Expressions.Expression<Func<string>> resource, params object[] args)
    {
        return string.Format(CultureInfo.CurrentCulture, Text(resource), args);
    }

    #endregion
}
