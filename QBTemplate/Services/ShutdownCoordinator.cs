using System.Diagnostics;
using libQBAvalonia.Settings;

namespace QBTemplate.Services;

// アプリが制御できる通常終了を、非同期の1経路にまとめる。UIスレッドから使うこと。
// 順序：アプリ固有の確認・非同期処理 → 設定保存（失敗したら記録） → StopAsync → Dispose → 終了コードの返却。
// OSの終了、強制終了、プロセスの停止などは対象外で、後始末を保証しない。
// 回復できない例外は呼び出し元へ伝える。
public sealed class ShutdownCoordinator
{
    public enum ShutdownState
    {
        Running,
        Stopping,
        Stopped,
    }

    private const int SuccessExitCode = 0;
    private const int SaveFailureExitCode = 1;

    private readonly Func<Task<bool>> _confirmAsync;
    private readonly Action _saveSettings;
    private readonly Action<SettingSaveException> _recordSaveFailure;
    private readonly Func<Task> _stopHostAsync;
    private readonly Action _disposeHost;

    public ShutdownCoordinator(
        Func<Task<bool>> confirmAsync,
        Action saveSettings,
        Action<SettingSaveException> recordSaveFailure,
        Func<Task> stopHostAsync,
        Action disposeHost)
    {
        _confirmAsync = confirmAsync;
        _saveSettings = saveSettings;
        _recordSaveFailure = recordSaveFailure;
        _stopHostAsync = stopHostAsync;
        _disposeHost = disposeHost;
    }

    public ShutdownState State { get; private set; } = ShutdownState.Running;

    // 戻り値は終了コード。終了が取り消された場合と、実行中・完了後の呼び出しは null
    public async Task<int?> RunAsync()
    {
        if (State != ShutdownState.Running)
        {
            return null;
        }

        State = ShutdownState.Stopping;

        if (!await _confirmAsync())
        {
            State = ShutdownState.Running;
            return null;
        }

        var exitCode = SuccessExitCode;
        try
        {
            try
            {
                _saveSettings();
            }
            catch (SettingSaveException ex)
            {
                // 保存に失敗しても終了は続け、記録して次回起動時に通知する
                Trace.TraceError($"Failed to save the settings: {ex}");
                RecordSaveFailure(ex);
                exitCode = SaveFailureExitCode;
            }

            await _stopHostAsync();
        }
        catch (Exception ex)
        {
            // 後続のDisposeも失敗すると元の例外が失われるため、先に記録する
            Trace.TraceError($"Shutdown failed: {ex}");
            throw;
        }
        finally
        {
            _disposeHost();
        }

        State = ShutdownState.Stopped;
        return exitCode;
    }

    private void RecordSaveFailure(SettingSaveException failure)
    {
        try
        {
            _recordSaveFailure(failure);
        }
        catch (Exception ex)
        {
            // 記録の失敗だけを伝えると元の保存失敗が失われるため、まとめて伝える
            throw new AggregateException("Failed to save the settings, and the failure could not be recorded.", failure, ex);
        }
    }
}
