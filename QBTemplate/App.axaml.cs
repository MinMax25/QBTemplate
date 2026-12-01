using System.Diagnostics;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.ProgressServices;
using libQBAvalonia.Settings;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.Views;
using QBTemplate.Models;
using QBTemplate.Services;

namespace QBTemplate;

public partial class App
    : Application
{
    private const int StartupFailureExitCode = 1;

    private static readonly string SettingFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Assembly.GetExecutingAssembly().GetName().Name,
        "Setting.toml");

    // 設定の保存先と別の場所に置く。未作成のフォルダでもパスを得るため、存在を確認しない
    private static readonly string ShutdownErrorFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
        Assembly.GetExecutingAssembly().GetName().Name,
        "Logs",
        "ShutdownError.toml");

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            OnStartup(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnStartup(IClassicDesktopStyleApplicationLifetime desktop)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var appLocation = AppContext.BaseDirectory;

        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        LocalizationManager.Instance.Initialize(Path.Combine(appLocation, "Languages"));

        SettingService.ApplyLanguage(SettingService.DefaultLanguage);

        RegisterDialogTexts();

        string appName = Assembly.GetExecutingAssembly().GetName().Name;

        var host = Host.CreateDefaultBuilder(desktop.Args)
                .ConfigureAppConfiguration(c =>
                {
                    c.SetBasePath(appLocation);
                })
                .ConfigureServices((_, services) => ConfigureServices(services))
                .Build();

        SettingLoadReport settingReport;
        try
        {
            settingReport = host.Services.GetRequiredService<ISettingService>().Load();
        }
        catch (SettingStoreException ex) when (StartupNotice.IsUserCorrectable(ex))
        {
            // Hostは未起動のため、同期で破棄してから通知する
            Trace.TraceError($"Failed to load the settings: {ex}");
            host.Dispose();
            ShowStartupFailure(desktop, appName, StartupNotice.LoadFailure(ex));
            return;
        }

        host.StartAsync().GetAwaiter().GetResult();

        var errorStore = new ShutdownErrorStore(ShutdownErrorFilePath);
        if (desktop.MainWindow is Window mainWindow)
        {
            AttachShutdown(desktop, mainWindow, CreateShutdownCoordinator(mainWindow, host, errorStore));
        }

        NotifyStartupReport(desktop, appName, settingReport, errorStore);
    }

    // 起動を意図的に中止する。通知が閉じたら、終了確認を経ずに終了コード1で終了する
    private static void ShowStartupFailure(IClassicDesktopStyleApplicationLifetime desktop, string appName, NoticeContent content)
    {
        var dialog = StartupNotice.CreateDialog(appName, content, DialogType.Error);
        desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        // 閉じる処理の内側で終了しないよう、Dispatcherへ後回しにする
        dialog.Closed += (_, _) => Dispatcher.UIThread.Post(() => desktop.Shutdown(StartupFailureExitCode));
        desktop.MainWindow = dialog;
        dialog.Show();
    }

    // 前回の終了時の保存失敗と、設定の読込結果を1つの通知にまとめる
    private static void NotifyStartupReport(
        IClassicDesktopStyleApplicationLifetime desktop,
        string appName,
        SettingLoadReport report,
        ShutdownErrorStore errorStore)
    {
        var errorReport = errorStore.Load();
        var content = StartupNotice.Combine(
            StartupNotice.FromShutdownError(errorStore.FilePath, errorReport),
            StartupNotice.FromReport(SettingFilePath, report));
        if (content == null)
        {
            return;
        }

        var dialog = StartupNotice.CreateDialog(appName, content, DialogType.Alert);
        if (errorReport != null)
        {
            StartupNotice.WhenClosedByUser(dialog, errorStore.DeleteNotified);
        }

        dialog.Show(desktop.MainWindow);
    }

    private static ShutdownCoordinator CreateShutdownCoordinator(Window mainWindow, IHost host, ShutdownErrorStore errorStore)
    {
        return new ShutdownCoordinator(
            confirmAsync: () => mainWindow.DataContext is IWindowClosingAware aware
                ? aware.OnWindowClosingAsync()
                : Task.FromResult(true),
            saveSettings: () => host.Services.GetRequiredService<ISettingService>().Save(),
            recordSaveFailure: errorStore.Record,
            stopHostAsync: () => host.StopAsync(),
            disposeHost: () => host.Dispose());
    }

    // 通常終了はメインウィンドウのClosingだけで受ける。×・Alt+F4・メニューの閉じる・TryShutdownが該当する。
    // 終了処理が完了するまで閉じる操作を取り消し、完了後に終了コードを指定して終了を要求し直す。
    // OSの終了は取り消さず、後始末も行わない
    internal static void AttachShutdown(IClassicDesktopStyleApplicationLifetime desktop, Window mainWindow, ShutdownCoordinator coordinator)
    {
        mainWindow.Closing += async (_, e) =>
        {
            if (e.CloseReason == WindowCloseReason.OSShutdown || coordinator.State == ShutdownCoordinator.ShutdownState.Stopped)
            {
                return;
            }

            e.Cancel = true;

            // 例外はUIの同期コンテキストからアプリの外へ伝わる
            var exitCode = await coordinator.RunAsync();
            if (exitCode is int code)
            {
                // 同期的に完了した場合に、このClosingの内側で閉じ直さないようにする
                Dispatcher.UIThread.Post(() => desktop.TryShutdown(code));
            }
        };
    }

    // 二重起動側からの要求で呼ばれる。メインウィンドウの生成前に届いた要求は、これから表示されるため何もしない
    public static void ActivateMainWindow()
    {
        if (Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: Window window })
        {
            return;
        }

        if (window is IShellWindow shellWindow)
        {
            shellWindow.ActivateWindow();
        }
        else
        {
            window.Activate();
        }
    }

    internal static void RegisterDialogTexts()
    {
        var localization = LocalizationManager.Instance;

        DialogTextProvider.OkButtonText = () => localization.Require(() => QBTemplate.Resources.Button_OK);
        DialogTextProvider.CancelButtonText = () => localization.Require(() => QBTemplate.Resources.Button_Cancel);
        DialogTextProvider.YesButtonText = () => localization.Require(() => QBTemplate.Resources.Button_Yes);
        DialogTextProvider.NoButtonText = () => localization.Require(() => QBTemplate.Resources.Button_No);
        DialogTextProvider.InformationTitle = () => localization.Require(() => QBTemplate.Resources.Title_Dialog_Information);
        DialogTextProvider.WarningTitle = () => localization.Require(() => QBTemplate.Resources.Title_Dialog_Warning);
        DialogTextProvider.ErrorTitle = () => localization.Require(() => QBTemplate.Resources.Title_Dialog_Error);
        DialogTextProvider.ConfirmTitle = () => localization.Require(() => QBTemplate.Resources.Title_Dialog_Confirm);
        DialogTextProvider.ClearButtonTooltip = () => localization.Require(() => QBTemplate.Resources.Title_Command_Clear);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddHostedService<ApplicationHostService>();

        services.AddSingleton<IPageService, PageService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<ISettingStore<AppSettings>>(
            new TomlSettingStore<AppSettings>(SettingFilePath));

        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IProgressDialogService, ProgressDialogService>();
        services.AddSingleton<IWindowService, WindowService>();

        DIAttributeRegistrar.Register(services, Assembly.GetExecutingAssembly());
    }
}
