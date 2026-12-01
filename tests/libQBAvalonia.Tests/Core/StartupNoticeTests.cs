using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using Xunit;
using QBTemplate.Models;
using QBTemplate.Services;

namespace libQBAvalonia.Tests;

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
    public void FromReport_InvalidFile_MentionsDefaultsAndTheBackupPath()
    {
        var backup = FilePath + ".20261121-153012.bak";

        var message = StartupNotice.FromReport(FilePath, new SettingLoadReport(backup, null));

        Assert.Contains(FilePath, message);
        Assert.Contains(backup, message);
        Assert.Contains("invalid", message);
        Assert.Contains("default settings", message);
    }

    [Fact]
    public void FromReport_InvalidLanguage_MentionsTheCodeAndFallback()
    {
        var message = StartupNotice.FromReport(FilePath, new SettingLoadReport(null, "xx-broken"));

        Assert.Contains("xx-broken", message);
        Assert.Contains("en-US", message);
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

        Assert.Contains("Access to the settings file was denied", read);
        Assert.Contains("access was denied while backing it up", backup);
        foreach (var message in new[] { read, backup })
        {
            Assert.Contains(FilePath, message);
            Assert.Contains("permissions", message);
            Assert.Contains("cannot start", message);
            // 例外の技術詳細は画面へ出さず、診断出力に残す
            Assert.DoesNotContain("technical detail", message);
        }
    }

    [Fact]
    public void SaveFailure_MentionsTheFileAndTheReason()
    {
        var message = StartupNotice.SaveFailure(new SettingSaveException(FilePath, new IOException("disk full")));

        Assert.Contains(FilePath, message);
        Assert.Contains("disk full", message);
        Assert.Contains("could not be saved", message);
    }

    [Fact]
    public void Messages_AreLocalized()
    {
        LocalizationManager.Instance.SetCulture("ja-JP");
        try
        {
            var message = StartupNotice.SaveFailure(new SettingSaveException(FilePath, new IOException("x")));

            Assert.Contains("保存できませんでした", message);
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
        await session.Dispatch(
            async () =>
            {
                var window = StartupNotice.CreateDialog("QBTemplate", "message body", DialogType.Error);
                var vm = (GenericDialogViewModel)window.DataContext!;
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                window.Closed += (_, _) => closed.SetResult();

                window.Show();
                Assert.True(window.IsVisible);
                Assert.Equal("message body", vm.Message);
                Assert.False(vm.ShowCancel);

                vm.OkCommand.Execute(null);
                // CompletionSource の継続が ThreadPool から Dispatcher.UIThread.Post(dialog.Close) を積むため、
                // Headless Dispatcher が処理され続ける Dispatch(Func<Task>) 内でクローズ完了を待機する。
                await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                Assert.False(window.IsVisible);
            },
            CancellationToken.None);
    }
}
