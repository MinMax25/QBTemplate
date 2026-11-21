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

            // メインウィンドウの生成はUIスレッドで行う必要があるため、同期的に起動する
            _host.StartAsync().GetAwaiter().GetResult();
        }

        // メインウィンドウが存在しないため、オーナーなしで表示できる共通ダイアログを使って通知する
        private static void ShowAlreadyRunning(IClassicDesktopStyleApplicationLifetime desktop, string appName)
        {
            var vm = new GenericDialogViewModel
            {
                Title = appName,
                Message = LocalizationManager.Instance.Require(() => QBTemplate.Resources.Alert_AlreadyRunning),
                ShowCancel = false
            };

            var dialog = new GenericDialog { DataContext = vm };
            vm.CompletionSource.Task.ContinueWith(_ => Dispatcher.UIThread.Post(dialog.Close));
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
            var settingFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting.toml");
            services.AddSingleton<ISettingStore<AppSettings>>(
                new TomlSettingStore<AppSettings>(settingFilePath));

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
            GetService<IDIContainer>()?.Flush();

            if (_host == null)
                return;

            await _host.StopAsync();
            _host.Dispose();
            _host = null;
        }
    }
}
