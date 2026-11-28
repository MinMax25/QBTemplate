using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.Tests.Support;
using QBTemplate.Models;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using Xunit;

namespace libQBAvalonia.Tests.Templates;

// 新規画面の Headless UI テスト実装雛形。
// 実 View と実コントロールを Window へホストし、操作結果の検証と Binding エラー 0 件の監視を行う。
// 新しい製品画面を追加した際は、このパターンを参考に実 View / ViewModel のテストを追加すること。
// 未実装の画面に対して空アサーションで PASS するテストは作成しない。
public sealed class PageHeadlessTestTemplate
{
    [Fact]
    public async Task SettingPage_HostsRealControlsAndUpdatesSettingsWithoutBindingErrors()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var originalCulture = QBTemplate.Resources.Culture?.Name ?? SettingService.DefaultLanguage;
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            SettingService.ApplyLanguage(SettingService.DefaultLanguage);

            using var isolated = new IsolatedTestDirectory("QBHeadlessTemplateTests");
            var settingPath = Path.Combine(isolated.TargetDirectory, "Setting.toml");
            var store = new TomlSettingStore<AppSettings>(settingPath);
            var settings = new SettingService(store, null!);
            settings.Load();

            using var vm = new SettingViewModel(settings);
            var view = new SettingPage(vm);
            var window = new Window { Content = view, Width = 900, Height = 600 };

            using var bindingCapture = BindingLogCaptureSink.BeginCapture();
            window.Show();
            try
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var comboBoxes = view.GetLogicalDescendants().OfType<ComboBox>().ToList();
                Assert.NotEmpty(comboBoxes);
                Assert.True(view.Bounds.Width > 0);
                Assert.Equal(settings.StartUpPage, comboBoxes[0].SelectedValue);
                Assert.Empty(bindingCapture.Errors);
            }
            finally
            {
                SettingService.ApplyLanguage(originalCulture);
                window.Close();
            }
        }, CancellationToken.None);
    }
}
