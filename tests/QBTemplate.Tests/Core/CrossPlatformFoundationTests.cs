using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Logging;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Tests.Support;
using QBTemplate.Contracts.Services;
using QBTemplate.Converters;
using QBTemplate.Models;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using Xunit;

namespace QBTemplate.Tests;

public sealed class CrossPlatformFoundationTests
{
    private sealed class CapturingTraceListener : TraceListener
    {
        public List<string> Messages { get; } = [];

        public override void Write(string? message)
        {
            if (message != null)
            {
                Messages.Add(message);
            }
        }

        public override void WriteLine(string? message)
        {
            if (message != null)
            {
                Messages.Add(message);
            }
        }
    }

    private sealed class StubNavigationService : INavigationService
    {
        public event EventHandler<string>? Navigated
        {
            add { }
            remove { }
        }

        public void Initialize(Avalonia.Controls.Panel enabledHost, Avalonia.Controls.ContentControl disabledHost)
        {
        }

        public bool NavigateTo(string pageKey, object? parameter = null) => false;

        public void UnsubscribeNavigation()
        {
        }
    }

    private sealed class StubWindowService : libQBAvalonia.WindowServices.IWindowService
    {
        public Task ShowWindowAsync<TWindow, TViewModel>(object? parameter = null, Avalonia.Controls.Window? owner = null)
            where TWindow : Avalonia.Controls.Window, new()
            where TViewModel : class
            => Task.CompletedTask;

        public Task ShowWindowWithCallbackAsync<TWindow, TViewModel, TResult>(
            object? parameter = null,
            Avalonia.Controls.Window? owner = null,
            Action<TResult?>? resultCallback = null)
            where TWindow : Avalonia.Controls.Window, new()
            where TViewModel : class
            => Task.CompletedTask;

        public void CloseWindow(Avalonia.Controls.Window window)
        {
        }
    }

    [Fact]
    public void AboutViewModel_ResolvesVersionFromAssemblyAttributesWithoutAssemblyLocation()
    {
        var version = AboutViewModel.ResolveVersion(typeof(QBTemplate.App).Assembly);

        Assert.Equal("1.0.0.0", version);

        using var vm = new AboutViewModel();
        // 版表記の語はローカライズされるため、版番号だけを確認する
        Assert.EndsWith(" 1.0.0.0", vm.Version);
        Assert.False(string.IsNullOrWhiteSpace(vm.License));
    }

    [Fact]
    public void FlagImageProvider_ResolvesCaseInsensitiveLanguagePackDirectory()
    {
        using var isolated = new IsolatedTestDirectory("QBFlagTests");
        var flagPath = isolated.CreateTargetFile(Path.Combine("Languages", "zh-TW", "tw.png"), "png");

        var resolved = FlagImageProvider.Resolve("zh-tw", isolated.TargetDirectory);

        Assert.Equal(flagPath, resolved);
    }

    [Fact]
    public void ShellViewModel_ResolveDocumentPath_NormalizesLanguageAndFallsBackToEnglish()
    {
        using var isolated = new IsolatedTestDirectory("QBManualTests");
        var enManual = isolated.CreateTargetFile(Path.Combine("Resources", "Document", "Manual", "en", "index.html"), "<html>en</html>");
        var jaManual = isolated.CreateTargetFile(Path.Combine("Resources", "Document", "Manual", "ja", "index.html"), "<html>ja</html>");
        var twManual = isolated.CreateTargetFile(Path.Combine("Languages", "zh-TW", "Manual", "index.html"), "<html>tw</html>");

        Assert.Equal(jaManual, ShellViewModel.ResolveDocumentPath(isolated.TargetDirectory, "ja-jp"));
        Assert.Equal(enManual, ShellViewModel.ResolveDocumentPath(isolated.TargetDirectory, "EN-us"));
        Assert.Equal(twManual, ShellViewModel.ResolveDocumentPath(isolated.TargetDirectory, "zh-tw"));
        Assert.Equal(enManual, ShellViewModel.ResolveDocumentPath(isolated.TargetDirectory, "fr-FR"));
    }

    [Fact]
    public async Task ShellViewModel_OpenDocumentAsync_SeparatesLocalizedUiErrorFromDiagnosticTrace()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        SettingService.ApplyLanguage("en-US");

        using var isolated = new IsolatedTestDirectory("QBOpenDocTests");
        isolated.CreateTargetFile(Path.Combine("Resources", "Document", "Manual", "en", "index.html"), "<html>en</html>");

        var dialog = new FakeDialogService();
        var settingPath = Path.Combine(isolated.TargetDirectory, "Setting.toml");
        var settingService = new SettingService(new TomlSettingStore<AppSettings>(settingPath), null!);
        settingService.Load();

        using var vm = new ShellViewModel(new StubNavigationService(), dialog, new StubWindowService(), settingService);

        using var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            await vm.OpenDocumentAsync(
                isolated.TargetDirectory,
                _ => throw new InvalidOperationException("RAW_INTERNAL_LAUNCHER_ERROR_TOKEN"));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // UI 通知はローカライズ済み文言のみとし、生の例外メッセージを含めない
        var error = Assert.Single(dialog.ErrorCalls);
        Assert.Equal(QBTemplate.Resources.Error_OpenDocumentFailed, error.Message);
        Assert.DoesNotContain("RAW_INTERNAL_LAUNCHER_ERROR_TOKEN", error.Message);

        // 診断ログには技術詳細を記録する
        Assert.Contains(listener.Messages, m => m.Contains("RAW_INTERNAL_LAUNCHER_ERROR_TOKEN", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ShellBindsTheMenuAndAllPageIconsInLightAndDarkThemes()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            using var vm = new ShellViewModel(new StubNavigationService(), new FakeDialogService(), new StubWindowService(), null!);
            using var capture = BindingLogCaptureSink.BeginCapture();
            var window = new ShellWindow(vm);
            window.Show();
            try
            {
                var app = Assert.IsAssignableFrom<Application>(Application.Current);
                Assert.True(app.TryGetResource("QBMenuIcon", ThemeVariant.Default, out var menuResource));
                var expected = vm.MenuItems.Concat(vm.OptionMenuItems).Select(item => item.Icon).Prepend(
                    Assert.IsType<StreamGeometry>(menuResource)).ToArray();
                Assert.Equal(9, expected.Distinct().Count());

                foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                {
                    window.RequestedThemeVariant = theme;
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Assert.Equal(theme, window.ActualThemeVariant);

                    var icons = window.GetVisualDescendants().OfType<PathIcon>().Where(icon => icon.IsEffectivelyVisible).ToArray();
                    foreach (var geometry in expected)
                    {
                        var bounds = Assert.IsType<StreamGeometry>(geometry).Bounds;
                        Assert.InRange(bounds.Left, 2, 21);
                        Assert.InRange(bounds.Top, 2, 21);
                        Assert.InRange(bounds.Right, 3, 22);
                        // The rounded pointer has a Bezier control point just below y=22.
                        Assert.InRange(bounds.Bottom, 3, 22.25);
                        var icon = Assert.Single(icons, icon => ReferenceEquals(geometry, icon.Data));
                        Assert.NotNull(icon.Foreground);
                        Assert.Equal(new Size(20, 20), icon.Bounds.Size);
                    }
                }

                Assert.Empty(capture.Errors);
            }
            finally
            {
                window.Close();
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void BindingLogCaptureSink_FormatsAvaloniaNamedTemplatesWithoutThrowingFormatException()
    {
        var formatted = BindingLogCaptureSink.FormatTemplate(
            "Error in binding to {Target}.{Property}: {Message}",
            "TextBlock",
            "Text",
            "Property not found");

        Assert.Equal("Error in binding to TextBlock.Text: Property not found", formatted);

        using var capture = BindingLogCaptureSink.BeginCapture();
        capture.Log(
            LogEventLevel.Error,
            LogArea.Binding,
            null,
            "Error in binding to {Target}.{Property}: {Message}",
            "ComboBox",
            "SelectedItem",
            "Null reference");

        var captured = Assert.Single(capture.Errors);
        Assert.Equal("Error in binding to ComboBox.SelectedItem: Null reference", captured);
    }

    [Fact]
    public async Task FakeDialogService_ImplementsFullIDialogServiceContract()
    {
        IDialogService service = new FakeDialogService
        {
            OpenFileResult = "open.txt",
            SaveFileResult = "save.txt",
            SelectFolderResult = "folder",
            GenericDialogResult = true,
            ThreeButtonResult = ThreeButtonDialogResult.Second,
            WarningResult = false,
            ConfirmResult = true,
        };

        Assert.Equal("open.txt", await service.ShowOpenFileDialog("open"));
        Assert.Equal("save.txt", await service.ShowSaveFileDialog("save"));
        Assert.Equal("folder", await service.ShowSelectFolderDialog("folder"));
        Assert.True(await service.ShowGenericDialogAsync(new GenericDialogOptions()));
        Assert.Equal(ThreeButtonDialogResult.Second, await service.ShowThreeButtonDialogAsync(new ThreeButtonDialogOptions()));
        await service.ShowInformationAsync("info");
        await service.ShowAlertAsync("alert");
        await service.ShowErrorAsync("error");
        Assert.False(await service.ShowWarningAsync("warn"));
        Assert.True(await service.ShowConfirmAsync("confirm"));
    }
}
