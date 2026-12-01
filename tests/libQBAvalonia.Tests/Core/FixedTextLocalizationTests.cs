using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.Tests.Support;
using QBTemplate.Models;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using Xunit;

namespace libQBAvalonia.Tests;

// 画面の固定文字列が日英で切り替わり、保存値は変わらないことを確認する
public sealed class FixedTextLocalizationTests
{
    private static Task RunLocalized(Action body) => HeadlessTestSession.Instance.Value.Dispatch(
        () =>
        {
            var originalCulture = QBTemplate.Resources.Culture?.Name ?? SettingService.DefaultLanguage;
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            SettingService.ApplyLanguage("en-US");
            try
            {
                body();
            }
            finally
            {
                SettingService.ApplyLanguage(originalCulture);
            }
        },
        CancellationToken.None);

    [Fact]
    public async Task SettingPage_TranslatesThemeAndColorNames_WithoutChangingTheSavedValue()
    {
        await RunLocalized(() =>
        {
            using var isolated = new IsolatedTestDirectory("QBFixedTextTests");
            var store = new TomlSettingStore<AppSettings>(Path.Combine(isolated.TargetDirectory, "Setting.toml"));
            var settings = new SettingService(store, null!);
            settings.Load();
            settings.ThemeColor = "Teal";
            using var vm = new SettingViewModel(settings);
            var view = new SettingPage(vm);
            var window = new Window { Content = view, Width = 900, Height = 600 };
            window.Show();
            try
            {
                Dispatcher.UIThread.RunJobs();
                var colorCombo = view.GetLogicalDescendants().OfType<ComboBox>()
                    .Single(c => ReferenceEquals(c.ItemsSource, vm.AccentColors));
                var radios = view.GetLogicalDescendants().OfType<RadioButton>().ToList();
                var header = view.GetLogicalDescendants().OfType<HeaderedContentControl>().Last();

                Assert.Equal("Theme", header.Header);
                Assert.Equal(["Light", "Dark"], radios.Select(r => r.Content));
                Assert.Equal("Teal", SelectedColorTitle(colorCombo));

                settings.Language = "ja-JP";
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.Equal("テーマ", header.Header);
                Assert.Equal(["ライト", "ダーク"], radios.Select(r => r.Content));
                Assert.Equal("青緑", SelectedColorTitle(colorCombo));
                Assert.Equal("Teal", colorCombo.SelectedValue);

                settings.Save();
                Assert.Equal("Teal", store.Load().Settings.ThemeColor);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static string SelectedColorTitle(ComboBox comboBox) =>
        ((SettingViewModel.AccentColorOption)comboBox.SelectedItem!).Title;

    [Fact]
    public async Task EveryAccentColor_HasADisplayNameInBothLanguages()
    {
        await RunLocalized(() =>
        {
            foreach (var key in ThemeSelectorService.AccentColors.Keys)
            {
                foreach (var culture in new[] { "en-US", "ja-JP" })
                {
                    SettingService.ApplyLanguage(culture);
                    Assert.NotNull(LocalizationManager.Instance[$"QBTemplate.Resources.Setting_Color_{key}"]);
                }
            }
        });
    }

    [Theory]
    [InlineData("en-US", "About QBTemplate", "License", "Version 1.0.0.0")]
    [InlineData("ja-JP", "QBTemplateについて", "ライセンス", "バージョン 1.0.0.0")]
    public async Task About_ShowsTitleLicenseHeadingAndVersionInTheCurrentLanguage(string culture, string title, string heading, string version)
    {
        await RunLocalized(() =>
        {
            SettingService.ApplyLanguage(culture);
            using var vm = new AboutViewModel();
            var view = new About { DataContext = vm };
            view.Show();
            try
            {
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(title, view.Title);
                Assert.Contains(heading, view.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
                Assert.Equal(version, vm.Version);
            }
            finally
            {
                view.Close();
            }
        });
    }

    [Fact]
    public async Task ClearButtonTextRegisteredByTheApp_FollowsTheLanguage()
    {
        await RunLocalized(() =>
        {
            QBTemplate.App.RegisterDialogTexts();
            var box = new TextBox { Text = "Filter" };
            box.Classes.Add("qb-clear-text");
            var window = new Window { Content = box, Width = 400, Height = 200 };
            window.Show();
            try
            {
                window.UpdateLayout();
                var button = box.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "QbClearTextButton");
                Assert.Equal("Clear", ToolTip.GetTip(button));

                SettingService.ApplyLanguage("ja-JP");
                Assert.Equal("クリア", ToolTip.GetTip(button));
                Assert.Equal("クリア", AutomationProperties.GetName(button));

                SettingService.ApplyLanguage("en-US");
                Assert.Equal("Clear", ToolTip.GetTip(button));
            }
            finally
            {
                window.Close();
            }
        });
    }
}
