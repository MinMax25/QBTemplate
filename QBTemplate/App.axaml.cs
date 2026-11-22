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
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Services;
using QBTemplate.Models;
using QBTemplate.Services;

namespace QBTemplate;

public partial class App
    : Application
{
    private static Mutex _mutex;

    public static T GetService<T>()
    {
        if (_host is not null && _host.Services.GetService<T>() is T service)
        {
            return service;
        }
        return default;
    }

    private static IHost _host;

    private static readonly string SettingFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Assembly.GetExecutingAssembly().GetName().Name,
        "Setting.toml");

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.Exit += OnExit;
            OnStartup(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnStartup(IClassicDesktopStyleApplicationLifetime desktop)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var appLocation = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location);

        LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
        LocalizationManager.Instance.Initialize(Path.Combine(appLocation, "Languages"));

        SettingService.ApplyLanguage(SettingService.DefaultLanguage);

        RegisterDialogTexts();

        bool isNewInstance;
        string appName = Assembly.GetExecutingAssembly().GetName().Name;
        _mutex = new Mutex(true, appName, out isNewInstance);

        if (!isNewInstance)
        {
            ShowAlreadyRunning(desktop, appName);
            return;
        }

        _host = Host.CreateDefaultBuilder(desktop.Args)
                .ConfigureAppConfiguration(c =>
                {
                    c.SetBasePath(appLocation);
                })
                .ConfigureServices(ConfigureServices)
                .Build();

        SettingLoadReport settingReport;
        try
        {
            settingReport = _host.Services.GetRequiredService<ISettingService>().Load();
        }
        catch (Exception ex)
        {
            AbortStartup(desktop, appName, ex);
            return;
        }

        _host.StartAsync().GetAwaiter().GetResult();

        NotifySettingReport(desktop, appName, settingReport);
    }

    private static void AbortStartup(IClassicDesktopStyleApplicationLifetime desktop, string appName, Exception exception)
    {
        _host.Dispose();
        _host = null;

        var dialog = StartupNotice.CreateDialog(appName, StartupNotice.StartupFailure(exception, SettingFilePath), DialogType.Error);
        desktop.MainWindow = dialog;
        dialog.Show();
    }

    private static void NotifySettingReport(IClassicDesktopStyleApplicationLifetime desktop, string appName, SettingLoadReport report)
    {
        var message = StartupNotice.FromReport(SettingFilePath, report);
        if (message == null)
        {
            return;
        }

        var dialog = StartupNotice.CreateDialog(appName, message, DialogType.Alert);
        dialog.Show(desktop.MainWindow);
    }

    private static void ShowAlreadyRunning(IClassicDesktopStyleApplicationLifetime desktop, string appName)
    {
        var message = LocalizationManager.Instance.Require(() => QBTemplate.Resources.Alert_AlreadyRunning);
        var dialog = StartupNotice.CreateDialog(appName, message, DialogType.Alert);
        desktop.MainWindow = dialog;
        dialog.Show();
    }

    private static void RegisterDialogTexts()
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

    private void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        services.AddHostedService<ApplicationHostService>();

        services.AddSingleton<IPageService, PageService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<ISettingStore<AppSettings>>(
            new TomlSettingStore<AppSettings>(SettingFilePath));

        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IProgressDialogService, ProgressDialogService>();
        services.AddSingleton<IWindowService, WindowService>();

        foreach (var t in GetDITargets().ToArray())
        {
            var attr = t.GetCustomAttribute<DIAttribute>();
            var attrtype = attr.GetType();

            if (attrtype.Name == typeof(DIWindowAttribute<,>).Name)
            {
                services.AddTransient(t);
                services.AddTransient(attr.Type1, attr.Type2);
            }
            else if (attrtype.Name == typeof(DIWindowAttribute<>).Name)
            {
                services.AddTransient(t);
                services.AddTransient(attr.Type1);
            }
            else if (attrtype.Name == typeof(DIPageAttribute<>).Name)
            {
                services.AddTransient(t);
                services.AddTransient(attr.Type1);
                services.AddSingleton(new PageRegistration(t, attr.Type1, ((DIPageAttribute)attr).CacheMode));
            }
            else if (attrtype.Name == typeof(DIUserControlAttribute<>).Name)
            {
                services.AddTransient(t);
                services.AddTransient(attr.Type1);
            }
            else if (attrtype.Name == typeof(DISingletonAttribute<>).Name)
            {
                services.AddSingleton(attr.Type1, t);
            }
            else if (attrtype == typeof(DISingletonAttribute))
            {
                services.AddSingleton(t);
            }
            else
            {
                throw new InvalidOperationException();
            }
        }

        services.Configure<AppConfig>(context.Configuration.GetSection(nameof(AppConfig)));
    }

    private static IEnumerable<Type> GetDITargets()
    {
        foreach (var t in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (t.GetCustomAttribute<DIAttribute>() is DIAttribute)
            {
                yield return t;
            }
        }
    }

    private async void OnExit(object sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        try
        {
            GetService<IDIContainer>()?.Flush();
        }
        catch (SettingSaveException ex)
        {
            var appName = Assembly.GetExecutingAssembly().GetName().Name;
            StartupNotice.TryShowAndWait(
                StartupNotice.CreateDialog(appName, StartupNotice.SaveFailure(ex), DialogType.Error));
        }

        if (_host == null)
            return;

        await _host.StopAsync();
        _host.Dispose();
        _host = null;
    }
}
