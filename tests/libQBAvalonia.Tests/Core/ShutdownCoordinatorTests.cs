using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using libQBAvalonia.Settings;
using QBTemplate.Services;
using Xunit;

namespace libQBAvalonia.Tests;

public sealed class ShutdownCoordinatorTests
{
    private const string SettingFile = @"C:\Users\test\AppData\Roaming\QBTemplate\Setting.toml";

    // 呼び出し順を記録する。確認と停止の完了は呼び出し側が制御できる
    private sealed class ShutdownSpy
    {
        public List<string> Calls { get; } = new();

        public Func<Task<bool>> Confirm { get; set; } = () => Task.FromResult(true);

        public Func<Task> Stop { get; set; } = () => Task.CompletedTask;

        public Exception? SaveException { get; set; }

        public Exception? RecordException { get; set; }

        public Exception? DisposeException { get; set; }

        public List<SettingSaveException> Recorded { get; } = new();

        public ShutdownCoordinator Create()
        {
            return new ShutdownCoordinator(
                confirmAsync: () =>
                {
                    Calls.Add("confirm");
                    return Confirm();
                },
                saveSettings: () =>
                {
                    Calls.Add("save");
                    if (SaveException != null)
                    {
                        throw SaveException;
                    }
                },
                recordSaveFailure: failure =>
                {
                    Calls.Add("record");
                    Recorded.Add(failure);
                    if (RecordException != null)
                    {
                        throw RecordException;
                    }
                },
                stopHostAsync: () =>
                {
                    Calls.Add("stop");
                    return Stop();
                },
                disposeHost: () =>
                {
                    Calls.Add("dispose");
                    if (DisposeException != null)
                    {
                        throw DisposeException;
                    }
                });
        }
    }

    [Fact]
    public async Task NormalShutdown_ConfirmsSavesStopsDisposesAndReturnsZero()
    {
        var stop = new TaskCompletionSource();
        var spy = new ShutdownSpy { Stop = () => stop.Task };
        var coordinator = spy.Create();

        var running = coordinator.RunAsync();

        // StopAsync の完了前は Dispose しない
        Assert.Equal(new[] { "confirm", "save", "stop" }, spy.Calls);
        Assert.Equal(ShutdownCoordinator.ShutdownState.Stopping, coordinator.State);

        stop.SetResult();

        Assert.Equal(0, await running);
        Assert.Equal(new[] { "confirm", "save", "stop", "dispose" }, spy.Calls);
        Assert.Equal(ShutdownCoordinator.ShutdownState.Stopped, coordinator.State);
    }

    [Fact]
    public void SynchronouslyCompletingSteps_CompleteWithoutYielding()
    {
        var coordinator = new ShutdownSpy().Create();

        var running = coordinator.RunAsync();

        Assert.True(running.IsCompletedSuccessfully);
        Assert.Equal(ShutdownCoordinator.ShutdownState.Stopped, coordinator.State);
    }

    [Fact]
    public async Task CancelledConfirmation_ReturnsToRunningAndCanBeRequestedAgain()
    {
        var spy = new ShutdownSpy { Confirm = () => Task.FromResult(false) };
        var coordinator = spy.Create();

        Assert.Null(await coordinator.RunAsync());
        Assert.Equal(new[] { "confirm" }, spy.Calls);
        Assert.Equal(ShutdownCoordinator.ShutdownState.Running, coordinator.State);

        spy.Confirm = () => Task.FromResult(true);

        Assert.Equal(0, await coordinator.RunAsync());
        Assert.Equal(new[] { "confirm", "confirm", "save", "stop", "dispose" }, spy.Calls);
    }

    [Fact]
    public async Task RequestsDuringAndAfterShutdown_ReturnNullWithoutRunningAgain()
    {
        var confirm = new TaskCompletionSource<bool>();
        var spy = new ShutdownSpy { Confirm = () => confirm.Task };
        var coordinator = spy.Create();

        var first = coordinator.RunAsync();
        Assert.Null(await coordinator.RunAsync());

        confirm.SetResult(true);
        Assert.Equal(0, await first);
        Assert.Null(await coordinator.RunAsync());
        Assert.Equal(new[] { "confirm", "save", "stop", "dispose" }, spy.Calls);
    }

    [Fact]
    public async Task SaveFailure_IsRecordedOnceThenStopsDisposesAndReturnsOne()
    {
        var failure = new SettingSaveException(SettingFile, new IOException("disk full"));
        var spy = new ShutdownSpy { SaveException = failure };
        var coordinator = spy.Create();

        Assert.Equal(1, await coordinator.RunAsync());
        Assert.Null(await coordinator.RunAsync());
        Assert.Equal(new[] { "confirm", "save", "record", "stop", "dispose" }, spy.Calls);
        Assert.Same(failure, Assert.Single(spy.Recorded));
        Assert.Equal(ShutdownCoordinator.ShutdownState.Stopped, coordinator.State);
    }

    [Fact]
    public async Task RecordFailure_DisposesAndPropagatesBothFailures()
    {
        var saveFailure = new SettingSaveException(SettingFile, new IOException("disk full"));
        var recordFailure = new SettingSaveException("ShutdownError.toml", new IOException("disk full"));
        var spy = new ShutdownSpy { SaveException = saveFailure, RecordException = recordFailure };

        var thrown = await Assert.ThrowsAsync<AggregateException>(() => spy.Create().RunAsync());

        Assert.Equal(new Exception[] { saveFailure, recordFailure }, thrown.InnerExceptions);
        Assert.Equal(new[] { "confirm", "save", "record", "dispose" }, spy.Calls);
    }

    [Fact]
    public async Task UnexpectedSaveFailure_DisposesAndPropagates()
    {
        var failure = new InvalidOperationException("save broke");
        var spy = new ShutdownSpy { SaveException = failure };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => spy.Create().RunAsync());

        Assert.Same(failure, thrown);
        Assert.Equal(new[] { "confirm", "save", "dispose" }, spy.Calls);
    }

    [Fact]
    public async Task StopFailure_DisposesAndPropagates()
    {
        var failure = new InvalidOperationException("stop failed");
        var spy = new ShutdownSpy { Stop = () => Task.FromException(failure) };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => spy.Create().RunAsync());

        Assert.Same(failure, thrown);
        Assert.Equal(new[] { "confirm", "save", "stop", "dispose" }, spy.Calls);
    }

    [Fact]
    public async Task DisposeFailure_Propagates()
    {
        var failure = new InvalidOperationException("dispose failed");
        var spy = new ShutdownSpy { DisposeException = failure };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => spy.Create().RunAsync());

        Assert.Same(failure, thrown);
    }

    [Fact]
    public async Task ConfirmationFailure_PropagatesWithoutSaving()
    {
        var failure = new InvalidOperationException("confirm failed");
        var spy = new ShutdownSpy { Confirm = () => Task.FromException<bool>(failure) };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => spy.Create().RunAsync());

        Assert.Same(failure, thrown);
        Assert.Equal(new[] { "confirm" }, spy.Calls);
    }

    // 確認するのはClosingハンドラーの判定（確認中の取消、取消後の復帰、終了処理完了後の通過）だけ。
    // lifetimeは開始していないため、完了後にアプリが自動で終了することは確認しない
    [Fact]
    public async Task MainWindowClosing_CancelsWhileConfirming_RestoresAfterCancel_AndPassesAfterCompletion()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(
            () =>
            {
                var confirm = new TaskCompletionSource<bool>();
                var spy = new ShutdownSpy { Confirm = () => confirm.Task };
                var coordinator = spy.Create();
                var window = new Window();
                var closed = false;
                window.Closed += (_, _) => closed = true;
                QBTemplate.App.AttachShutdown(new ClassicDesktopStyleApplicationLifetime(), window, coordinator);
                window.Show();

                // 確認の完了待ちと、その間の再要求では閉じない
                window.Close();
                window.Close();
                Assert.False(closed);
                Assert.Equal(new[] { "confirm" }, spy.Calls);

                // 取り消すと通常状態に戻る
                confirm.SetResult(false);
                Dispatcher.UIThread.RunJobs();
                Assert.False(closed);
                Assert.Equal(ShutdownCoordinator.ShutdownState.Running, coordinator.State);

                confirm = new TaskCompletionSource<bool>();
                confirm.SetResult(true);
                window.Close();
                Assert.False(closed);
                Assert.Equal(ShutdownCoordinator.ShutdownState.Stopped, coordinator.State);

                // 後回しにされた終了要求を処理する前に閉じ、完了後のClosingが通過することを確認する
                window.Close();
                Assert.True(closed);
                Dispatcher.UIThread.RunJobs();
            },
            CancellationToken.None);
    }
}
