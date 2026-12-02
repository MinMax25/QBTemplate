using System.Reflection;
using Avalonia;
using Avalonia.Threading;
using QBTemplate.Models;
using QBTemplate.Utilities;

namespace QBTemplate;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (AppOptions.AllowMultipleInstances)
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        var appName = Assembly.GetExecutingAssembly().GetName().Name;
        return RunSingleInstanceStartup(
            appName,
            SingleInstanceGuard.TryAcquire,
            SingleInstanceGuard.RequestActivation,
            guard => BuildAvaloniaApp()
                .AfterSetup(_ => guard.StartServer(() => Dispatcher.UIThread.Post(App.ActivateMainWindow)))
                .StartWithClassicDesktopLifetime(args));
    }

    // Avalonia初期化の前に排他を判定する。戻り値はプロセスの終了コード。
    // - AlreadyRunning：先行インスタンスへ前面化要求を送り、UIを作らず終了する（終了コード 0）
    // - Acquired：排他を保持した状態でアプリを起動し、アプリの終了コードを返す
    // 排他を確立できない例外は伝播する（排他範囲は縮小せず、前面化も要求しない）
    internal static int RunSingleInstanceStartup(
        string appName,
        Func<string, SingleInstanceAcquireResult> tryAcquire,
        Func<string, bool> requestActivation,
        Func<SingleInstanceGuard, int> startApplication)
    {
        var result = tryAcquire(appName);
        if (result.Status == SingleInstanceAcquireStatus.AlreadyRunning)
        {
            requestActivation(appName);
            return 0;
        }

        using (result.Guard)
        {
            return startApplication(result.Guard);
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

        // Linuxでは既定フォントを明示する（Windows・macOSでは何もしない）。詳細は LinuxDefaultFont を参照
        var fontOptions = LinuxDefaultFont.CreateOptions(OperatingSystem.IsLinux(), LinuxDefaultFont.SelectInstalled);
        return fontOptions is null ? builder : builder.With(fontOptions);
    }
}
