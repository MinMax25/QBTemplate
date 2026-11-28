using System.Reflection;
using Avalonia;
using Avalonia.Threading;
using QBTemplate.Models;
using QBTemplate.Utilities;

namespace QBTemplate;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (AppOptions.AllowMultipleInstances)
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return;
        }

        var appName = Assembly.GetExecutingAssembly().GetName().Name;
        var exitCode = RunSingleInstanceStartup(
            appName,
            SingleInstanceGuard.TryAcquire,
            SingleInstanceGuard.RequestActivation,
            ReportSingleInstanceFailure,
            guard => BuildAvaloniaApp()
                .AfterSetup(_ => guard.StartServer(() => Dispatcher.UIThread.Post(App.ActivateMainWindow)))
                .StartWithClassicDesktopLifetime(args));

        if (exitCode != 0)
        {
            Environment.ExitCode = exitCode;
        }
    }

    // Avalonia初期化の前に排他を判定する。
    // - AlreadyRunning：先行インスタンスへ前面化要求を送り、UIを作らず終了する（終了コード 0）
    // - Failed：ユーザー単位排他を確立できなかったため、排他範囲を縮小せずエラー通知して起動を中止する（終了コード 1）
    // - Acquired：排他を保持した状態でアプリを起動する（終了コード 0）
    internal static int RunSingleInstanceStartup(
        string appName,
        Func<string, SingleInstanceAcquireResult> tryAcquire,
        Func<string, bool> requestActivation,
        Action<string, Exception> reportFailure,
        Action<SingleInstanceGuard> startApplication)
    {
        var result = tryAcquire(appName);
        switch (result.Status)
        {
            case SingleInstanceAcquireStatus.AlreadyRunning:
                requestActivation(appName);
                return 0;

            case SingleInstanceAcquireStatus.Failed:
                reportFailure(appName, result.Error);
                return 1;

            case SingleInstanceAcquireStatus.Acquired:
                using (result.Guard)
                {
                    startApplication(result.Guard);
                }

                return 0;

            default:
                reportFailure(appName, result.Error);
                return 1;
        }
    }

    private static void ReportSingleInstanceFailure(string appName, Exception error)
    {
        // 技術詳細は SingleInstanceGuard 側で Trace.TraceError 済み。
        // Avalonia 未初期化の段階であるため、ローカライズ済み文言を標準エラー出力へ通知して安全に終了する。
        var message = Resources.Startup_Error_SingleInstanceFailed;
        Console.Error.WriteLine($"[{appName}] {message}");
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
