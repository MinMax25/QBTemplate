using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using Xunit;
using QBTemplate.Models;
using QBTemplate.Services;

namespace QBTemplate.Tests;

public class StartupNoticeTests
{
    private const string FilePath = @"C:\Users\test\AppData\Roaming\QBTemplate\Setting.toml";

    public StartupNoticeTests()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        LocalizationManager.Instance.SetCulture("en-US");
    }

    [Fact]
    public void FromReport_ReturnsNullWhenThereIsNothingToTell()
    {
        Assert.Null(StartupNotice.FromReport(FilePath, new SettingLoadReport(null, null)));
    }

    [Fact]
    public void FromReport_InvalidFile_TellsTheDefaultsAndListsBothPathsSeparately()
    {
        var backup = FilePath + ".20261121-153012.bak";

        var content = StartupNotice.FromReport(FilePath, new SettingLoadReport(backup, null));

        Assert.Contains("invalid", content.Message);
        Assert.Contains("default settings", content.Message);
        Assert.DoesNotContain(FilePath, content.Message);
        Assert.Equal([("Settings file", FilePath), ("Backup of the original file", backup)], Paths(content));
    }

    [Fact]
    public void FromReport_InvalidLanguage_MentionsTheCodeAndFallback()
    {
        var content = StartupNotice.FromReport(FilePath, new SettingLoadReport(null, "xx-broken"));

        Assert.Contains("xx-broken", content.Message);
        Assert.Contains("en-US", content.Message);
        Assert.Empty(content.Paths);
    }

    [Fact]
    public void IsUserCorrectable_AcceptsOnlyAccessDenialWhileLoading()
    {
        var denied = new UnauthorizedAccessException("denied");
        var io = new IOException("sharing violation");

        Assert.True(StartupNotice.IsUserCorrectable(new SettingReadException(FilePath, denied)));
        Assert.True(StartupNotice.IsUserCorrectable(new SettingBackupException(FilePath, denied)));
        Assert.False(StartupNotice.IsUserCorrectable(new SettingReadException(FilePath, io)));
        Assert.False(StartupNotice.IsUserCorrectable(new SettingBackupException(FilePath, io)));
        Assert.False(StartupNotice.IsUserCorrectable(new SettingSaveException(FilePath, denied)));
    }

    [Fact]
    public void LoadFailure_TellsTheTargetCauseAndRemedy_ForReadAndBackup()
    {
        var denied = new UnauthorizedAccessException("technical detail");

        var read = StartupNotice.LoadFailure(new SettingReadException(FilePath, denied));
        var backup = StartupNotice.LoadFailure(new SettingBackupException(FilePath, denied));

        Assert.Contains("Access to the settings file was denied", read.Message);
        Assert.Contains("access was denied while backing it up", backup.Message);
        foreach (var content in new[] { read, backup })
        {
            Assert.Equal([("Settings file", FilePath)], Paths(content));
            Assert.Contains("permissions", content.Message);
            Assert.Contains("cannot start", content.Message);
            // 例外の技術詳細は画面へ出さず、診断出力に残す
            Assert.DoesNotContain("technical detail", content.Message);
        }
    }

    private static ShutdownErrorReport SaveFailureReport() => new(new ShutdownErrorRecord
    {
        OccurredAt = new DateTimeOffset(2026, 12, 1, 9, 30, 0, TimeSpan.Zero),
        FilePath = FilePath,
        Reason = "disk full",
        ExceptionDetail = "technical stack trace",
    });

    [Fact]
    public void FromShutdownError_ReturnsNullWithoutARecord()
    {
        Assert.Null(StartupNotice.FromShutdownError("record.toml", null));
    }

    [Fact]
    public void FromShutdownError_TellsWhenAndWhyWithTheFileAsAPathItem_WithoutTheExceptionDetail()
    {
        var content = StartupNotice.FromShutdownError("record.toml", SaveFailureReport());

        Assert.Contains("could not be saved", content.Message);
        Assert.Contains("2026", content.Message);
        Assert.Contains("disk full", content.Message);
        Assert.DoesNotContain("technical stack trace", content.Message);
        Assert.DoesNotContain(FilePath, content.Message);
        Assert.Equal([("Settings file", FilePath)], Paths(content));
    }

    [Theory]
    [InlineData("record.toml.bak")]
    [InlineData(null)]
    public void FromShutdownError_UnreadableRecord_ListsTheRecordAndTheBackupWhenThereIsOne(string? backupPath)
    {
        var content = StartupNotice.FromShutdownError("record.toml", new ShutdownErrorReport(null!, backupPath!));

        Assert.Contains("could not be read", content.Message);
        (string, string)[] expected = backupPath == null
            ? [("Failure record file", "record.toml")]
            : [("Failure record file", "record.toml"), ("Backup of the original record", backupPath)];
        Assert.Equal(expected, Paths(content));
    }

    [Fact]
    public void Combine_JoinsTheMessagesAndListsThePathsInOrder()
    {
        var first = new NoticeContent("a", [new DialogPathItem("A", "1")]);
        var second = new NoticeContent("b", [new DialogPathItem("B", "2")]);

        Assert.Null(StartupNotice.Combine(null!, null!));
        Assert.Equal("a", StartupNotice.Combine(first, null!).Message);
        var combined = StartupNotice.Combine(first, second);
        Assert.Equal($"a{Environment.NewLine}{Environment.NewLine}b", combined.Message);
        Assert.Equal([("A", "1"), ("B", "2")], Paths(combined));
    }

    private static IEnumerable<(string, string)> Paths(NoticeContent content) => content.Paths.Select(p => (p.Label, p.Path));

    [Fact]
    public void Messages_AreLocalized()
    {
        LocalizationManager.Instance.SetCulture("ja-JP");
        try
        {
            var content = StartupNotice.FromShutdownError("record.toml", SaveFailureReport());

            Assert.Contains("保存できませんでした", content.Message);
            Assert.Equal([("設定ファイル", FilePath)], Paths(content));
        }
        finally
        {
            LocalizationManager.Instance.SetCulture("en-US");
        }
    }

    [Fact]
    public async Task Dialog_ShowsWithoutOwnerAndClosesWhenConfirmed()
    {
        var session = HeadlessTestSession.Instance.Value;
        // 値を返すラムダにする。値がないと内側のTaskが待たれず、後半の検証が結果に反映されない
        await session.Dispatch(
            async () =>
            {
                var window = StartupNotice.CreateDialog("QBTemplate", new NoticeContent("message body", [new DialogPathItem("Settings file", FilePath)]), DialogType.Error);
                var vm = (GenericDialogViewModel)window.DataContext!;
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                window.Closed += (_, _) => closed.SetResult();

                window.Show();
                Assert.True(window.IsVisible);
                Assert.Equal("message body", vm.Message);
                Assert.Equal(FilePath, Assert.Single(vm.PathItems).Path);
                Assert.False(vm.ShowCancel);
                var icon = window.FindControl<PathIcon>("DialogIcon");
                Assert.IsType<StreamGeometry>(icon?.Data);
                Assert.Same(Brushes.Red, icon.Foreground);

                vm.OkCommand.Execute(null);
                // CompletionSource の継続が ThreadPool から Dispatcher.UIThread.Post(dialog.Close) を積むため、
                // Headless Dispatcher が処理され続ける Dispatch(Func<Task>) 内でクローズ完了を待機する。
                await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                Assert.False(window.IsVisible);
                return true;
            },
            CancellationToken.None);
    }

    [Theory]
    [InlineData("ok", true)]
    [InlineData("close", true)]
    [InlineData("escape", true)]
    [InlineData("owner", false)]
    [InlineData("owner-cancelled-then-close", true)]
    public async Task WhenClosedByUser_RunsOnlyWhenTheUserClosesTheNotice(string operation, bool expected)
    {
        // 値を返すラムダにする。値がないと内側のTaskが待たれず、後半の検証が結果に反映されない
        await HeadlessTestSession.Instance.Value.Dispatch(
            async () =>
            {
                var owner = new Window();
                owner.Show();
                var dialog = StartupNotice.CreateDialog("QBTemplate", new NoticeContent("message body", []), DialogType.Alert);
                var calls = 0;
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                StartupNotice.WhenClosedByUser(dialog, () => calls++);
                dialog.Closed += (_, _) => closed.SetResult();
                _ = dialog.ShowDialog(owner);

                switch (operation)
                {
                    case "ok":
                        ((GenericDialogViewModel)dialog.DataContext!).OkCommand.Execute(null);
                        break;
                    case "close":
                        dialog.Close();
                        break;
                    case "escape":
                        dialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                        break;
                    case "owner":
                        owner.Close();
                        break;
                    default:
                        // 本体の終了が取り消されても通知は開いたままで、その後の利用者の操作は対象になる
                        EventHandler<WindowClosingEventArgs> cancel = (_, e) => e.Cancel = true;
                        owner.Closing += cancel;
                        owner.Close();
                        Assert.True(dialog.IsVisible);
                        Assert.Equal(0, calls);
                        dialog.Close();
                        owner.Closing -= cancel;
                        break;
                }

                await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                Assert.Equal(expected ? 1 : 0, calls);
                owner.Close();
                return true;
            },
            CancellationToken.None);
    }
}
