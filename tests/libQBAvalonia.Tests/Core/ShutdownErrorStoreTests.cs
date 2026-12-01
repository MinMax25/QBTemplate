using libQBAvalonia.DialogServices;
using libQBAvalonia.Settings;
using libQBAvalonia.Tests.Support;
using QBTemplate.Services;
using Xunit;

namespace libQBAvalonia.Tests;

public sealed class ShutdownErrorStoreTests : IDisposable
{
    private readonly IsolatedTestDirectory _directory = new("QBShutdownErrorTests");

    private string RecordPath => Path.Combine(_directory.TargetDirectory, "Logs", "ShutdownError.toml");

    public void Dispose() => _directory.Dispose();

    private static SettingSaveException Failure(string reason) => new("Setting.toml", new IOException(reason));

    [Fact]
    public void Load_WithoutARecord_ReturnsNull()
    {
        Assert.Null(new ShutdownErrorStore(RecordPath).Load());
    }

    [Fact]
    public void RecordedFailure_RoundTripsIncludingMultilineDetails()
    {
        var reason = "line1\r\nline2\n\"quoted\" \"\"\" C:\\path\\file 日本語";
        var failure = Failure(reason);
        var before = DateTimeOffset.Now.AddSeconds(-1);
        new ShutdownErrorStore(RecordPath).Record(failure);

        var report = new ShutdownErrorStore(RecordPath).Load();

        Assert.NotNull(report);
        Assert.Null(report.BackupPath);
        Assert.Equal("Setting.toml", report.Record.FilePath);
        Assert.Equal(reason, report.Record.Reason);
        Assert.Equal(failure.ToString(), report.Record.ExceptionDetail);
        Assert.InRange(report.Record.OccurredAt, before, DateTimeOffset.Now.AddSeconds(1));
    }

    [Fact]
    public void OnlyTheLatestFailureIsKept_AndLoadingDoesNotRemoveIt()
    {
        var store = new ShutdownErrorStore(RecordPath);
        store.Record(Failure("first"));
        store.Record(Failure("second"));

        Assert.Equal("second", store.Load().Record.Reason);
        Assert.Equal("second", store.Load().Record.Reason);
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(RecordPath)!));
    }

    [Fact]
    public void DeleteNotified_RemovesTheLoadedRecord()
    {
        new ShutdownErrorStore(RecordPath).Record(Failure("x"));
        var store = new ShutdownErrorStore(RecordPath);
        store.Load();

        store.DeleteNotified();

        Assert.Null(store.Load());
    }

    [Fact]
    public void DeleteNotified_KeepsARecordSavedAfterTheNotifiedOneWasLoaded()
    {
        new ShutdownErrorStore(RecordPath).Record(Failure("notified"));
        var store = new ShutdownErrorStore(RecordPath);
        Assert.Equal("notified", store.Load().Record.Reason);
        store.Record(Failure("not yet notified"));

        // 古い通知を閉じても、後から保存した記録は残る
        store.DeleteNotified();

        // 次回起動で通知した後は、通常どおり削除する
        var next = new ShutdownErrorStore(RecordPath);
        Assert.Equal("not yet notified", next.Load().Record.Reason);
        next.DeleteNotified();
        Assert.Null(next.Load());
    }

    [Fact]
    public async Task ClosingTheOldNoticeWhileStopping_KeepsTheNewlyRecordedFailure()
    {
        new ShutdownErrorStore(RecordPath).Record(Failure("previous run"));
        var store = new ShutdownErrorStore(RecordPath);
        store.Load();

        // 値を返すラムダにする。値がないと内側のTaskが待たれず、後半の検証が結果に反映されない
        await HeadlessTestSession.Instance.Value.Dispatch(
            async () =>
            {
                var notice = StartupNotice.CreateDialog("QBTemplate", new QBTemplate.Models.NoticeContent("message body", []), DialogType.Alert);
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                StartupNotice.WhenClosedByUser(notice, store.DeleteNotified);
                notice.Closed += (_, _) => closed.SetResult();
                notice.Show();

                var stop = new TaskCompletionSource();
                var coordinator = new ShutdownCoordinator(
                    confirmAsync: () => Task.FromResult(true),
                    saveSettings: () => throw Failure("this run"),
                    recordSaveFailure: store.Record,
                    stopHostAsync: () => stop.Task,
                    disposeHost: () => { });
                var running = coordinator.RunAsync();

                // 停止処理の完了を待つ間に、利用者が前回の通知を閉じる
                notice.Close();
                await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                stop.SetResult();
                Assert.Equal(1, await running);
                return true;
            },
            CancellationToken.None);

        Assert.Equal("this run", new ShutdownErrorStore(RecordPath).Load().Record.Reason);
    }

    [Fact]
    public void InvalidRecord_IsReportedWithTheBackup_AndTheOriginalRemainsUntilDeleted()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(RecordPath)!);
        File.WriteAllText(RecordPath, "not = = toml");

        var report = new ShutdownErrorStore(RecordPath).Load();

        Assert.Null(report.Record);
        Assert.Equal("not = = toml", File.ReadAllText(report.BackupPath));
        Assert.True(File.Exists(RecordPath));
    }

    [Fact]
    public void RecordMissingRequiredValues_IsReportedAsUnreadableWithoutABackup()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(RecordPath)!);
        File.WriteAllText(RecordPath, "FilePath = \"Setting.toml\"\n");

        var report = new ShutdownErrorStore(RecordPath).Load();

        Assert.Null(report.Record);
        Assert.Null(report.BackupPath);
        Assert.True(File.Exists(RecordPath));
    }

    [Fact]
    public void Record_WhenItCannotBeWritten_Propagates()
    {
        // 親フォルダの位置にファイルがあるため、記録先を作成できない
        var blocker = _directory.CreateTargetFile("Logs", "file");

        Assert.Throws<SettingSaveException>(() => new ShutdownErrorStore(RecordPath).Record(Failure("x")));
        Assert.Equal("file", File.ReadAllText(blocker));
    }

    [Fact]
    public void LoadAndDelete_WhenTheRecordCannotBeAccessed_Propagate()
    {
        // 記録ファイルの位置にフォルダがあるため、読み込みも削除もできない
        Directory.CreateDirectory(RecordPath);
        var store = new ShutdownErrorStore(RecordPath);

        Assert.Throws<SettingReadException>(() => store.Load());
        Assert.ThrowsAny<Exception>(() => store.DeleteNotified());
    }
}
