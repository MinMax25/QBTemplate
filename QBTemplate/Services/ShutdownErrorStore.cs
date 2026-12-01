using libQBAvalonia.Settings;
using QBTemplate.Models;

namespace QBTemplate.Services;

// 終了時の保存失敗の記録を、設定とは別のファイルに1件だけ保持する。
// 保存・読込・削除の失敗は捕捉せず呼び出し元へ伝える。UIスレッドから使うこと。
// 通知した記録と削除する記録の対応は、同じインスタンス内でだけ保証する（別プロセスの書き込みは区別しない）
public sealed class ShutdownErrorStore
{
    private readonly TomlSettingStore<ShutdownErrorRecord> _store;
    private readonly TimeProvider _timeProvider;

    // 直近の読み込みの後に、新しい記録を保存したかどうか
    private bool _recordedSinceLoad;

    public ShutdownErrorStore(string filePath, TimeProvider timeProvider = null)
    {
        FilePath = filePath;
        _store = new TomlSettingStore<ShutdownErrorRecord>(filePath);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string FilePath { get; }

    public void Record(SettingSaveException failure)
    {
        _store.Save(new ShutdownErrorRecord
        {
            OccurredAt = _timeProvider.GetLocalNow(),
            FilePath = failure.FilePath,
            Reason = failure.InnerException?.Message ?? failure.Message,
            ExceptionDetail = failure.ToString(),
        });
        _recordedSinceLoad = true;
    }

    // 記録がなければnull。通常の保存が成功しても、通知するまで記録は残る
    public ShutdownErrorReport Load()
    {
        var result = _store.Load();
        _recordedSinceLoad = false;
        return result.Status switch
        {
            SettingLoadStatus.FileNotFound => null,
            SettingLoadStatus.Loaded when IsComplete(result.Settings) => new ShutdownErrorReport(result.Settings),
            _ => new ShutdownErrorReport(null, result.BackupPath),
        };
    }

    // 通知した記録を削除する。読み込んだ後に保存した記録はまだ通知していないため、残す
    public void DeleteNotified()
    {
        if (_recordedSinceLoad)
        {
            return;
        }

        File.Delete(FilePath);
    }

    private static bool IsComplete(ShutdownErrorRecord record)
    {
        return record.OccurredAt != default
            && !string.IsNullOrWhiteSpace(record.FilePath)
            && !string.IsNullOrWhiteSpace(record.Reason)
            && !string.IsNullOrWhiteSpace(record.ExceptionDetail);
    }
}
