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

namespace QBTemplate
{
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

        // 設定ファイルの既定の保存先。実行ディレクトリではなく、ユーザーが通常書き込める
        // %APPDATA%\<アプリ名>\Setting.toml とする(Windowsの既知フォルダAPIで解決する)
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

            // 設定の読み込み前(読み取り失敗による起動中止の通知など)もOSのUI言語に依存しないよう、
            // 初期言語をen-USに統一する。読み込みに成功したら、保存済みの言語がSettingServiceで適用される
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

            // 設定の読み込みはメインウィンドウの生成前に行い、読み取れない場合は通常起動を中止する
            SettingLoadReport settingReport;
            try
            {
                settingReport = _host.Services.GetRequiredService<ISettingService>().Load();
            }
            catch (Exception ex)
            {
                // 設定の入出力失敗に限らず、予期しない例外でも既定設定で起動を続けず、原本を保護して中止する
                AbortStartup(desktop, appName, ex);
                return;
            }

            // メインウィンドウの生成はUIスレッドで行う必要があるため、同期的に起動する
            _host.StartAsync().GetAwaiter().GetResult();

            NotifySettingReport(desktop, appName, settingReport);
        }

        // 設定ファイルを保護するため通常起動を中止し、理由を通知する。
        // ホストを破棄して_hostをnullに戻すことで、終了時に設定が保存(上書き)されないようにする
        private static void AbortStartup(IClassicDesktopStyleApplicationLifetime desktop, string appName, Exception exception)
        {
            _host.Dispose();
            _host = null;

            var dialog = StartupNotice.CreateDialog(appName, StartupNotice.StartupFailure(exception, SettingFilePath), DialogType.Error);
            desktop.MainWindow = dialog;
            dialog.Show();
        }

        // 起動は継続するが通知が必要な事象(設定の不正)を、メインウィンドウをオーナーにして表示する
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

        // メインウィンドウが存在しないため、オーナーなしで表示できる共通ダイアログを使って通知する
        private static void ShowAlreadyRunning(IClassicDesktopStyleApplicationLifetime desktop, string appName)
        {
            var message = LocalizationManager.Instance.Require(() => QBTemplate.Resources.Alert_AlreadyRunning);
            var dialog = StartupNotice.CreateDialog(appName, message, DialogType.Alert);
            desktop.MainWindow = dialog;
            dialog.Show();
        }

        // libQBAvaloniaの共通ダイアログ/共通コントロールが使う既定文言を、
        // 現在の言語に追従する形でLocalizationManager経由に差し替える。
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
            // App Host
            services.AddHostedService<ApplicationHostService>();

            // Services
            services.AddSingleton<IPageService, PageService>();
            services.AddSingleton<INavigationService, NavigationService>();

            // 設定ストア(ジェネリック型のためDI属性スキャンの対象外。ここで手動登録する)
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
                    // ナビゲーション対象のページ。View/ViewModelを登録し、キャッシュ方式をPageServiceへ渡す
                    services.AddTransient(t);
                    services.AddTransient(attr.Type1);
                    services.AddSingleton(new PageRegistration(t, attr.Type1, ((DIPageAttribute)attr).CacheMode));
                }
                else if (attrtype.Name == typeof(DIUserControlAttribute<>).Name)
                {
                    // 通常のUserControlとViewModel。ナビゲーション対象には登録しない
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

            // Configuration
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
                // 保存に失敗しても終了は止めず、失敗を確実に通知する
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
}
