using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace QBTemplate.Utilities;

public enum SingleInstanceAcquireStatus
{
    Acquired,
    AlreadyRunning,
    Failed,
}

public readonly record struct SingleInstanceAcquireResult(
    SingleInstanceAcquireStatus Status,
    SingleInstanceGuard Guard,
    Exception Error);

// 単一起動の排他（ユーザー単位の名前付きMutex）と、既存プロセスへの前面化要求（GUIセッション単位の名前付きパイプ）を担当する。
// 契約：
// 1. 排他範囲：.NET 10 の NamedWaitHandleOptions（CurrentUserOnly = true, CurrentSessionOnly = false）により、
//    同一ユーザー内でセッションをまたいで 1 インスタンスに制限する（設定ファイル等のユーザー単位資産を保護する）。
//    ユーザー単位の排他を確立できない場合（UnauthorizedAccessException 等）はセッション単位へ縮小フォールバックせず、
//    診断ログを記録して Failed を返し、起動を安全に中止する。
// 2. 前面化IPC：同一ユーザーかつ同一GUIセッションの先行インスタンスへ前面化を要求する。
//    - Windows：Process.SessionId（WTSセッションID）でGUIセッションを識別する。
//    - Linux：XDG_SESSION_ID → WAYLAND_DISPLAY → DISPLAY の優先順でGUIセッションを識別し、POSIXのgetsid()に依存しない。
//    - macOS：POSIXのgetsid()に依存せず "macos-default" を使用する（通常の単一Aquaセッション前提。同一ユーザーの複数GUIセッション分離は未対応）。
// 3. パイプ名：macOSのUnixドメインソケット（sun_path 104バイト上限、Linuxは108バイト上限）に抵触しないよう、
//    短い固定長ハッシュ名（21文字）を使用する。異常に長いTMPDIRやマルチバイト非ASCIIパスで上限を超過する場合は、
//    クラッシュさせず診断ログを記録してIPCを安全に諦める。
// 4. 接続失敗時：別GUIセッションやサーバー未準備等で接続できない場合はタイムアウト後にfalseを返し、新規ウィンドウを作らず終了する。
// Mutexは取得したスレッド（Main）で保持し、同じスレッドのDisposeで解放する。
public sealed class SingleInstanceGuard : IDisposable
{
    private const string ActivateCommand = "Activate";
    internal const int MacOsUnixDomainSocketMaxBytes = 104;
    internal const int LinuxUnixDomainSocketMaxBytes = 108;

    internal static readonly NamedWaitHandleOptions UserExclusionMutexOptions = new()
    {
        CurrentUserOnly = true,
        CurrentSessionOnly = false,
    };

    // 起動直後はサーバー準備までに時間差があるため、二重起動側は有界の再試行で待つ
    private static readonly TimeSpan DefaultRetryLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DefaultRetryInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan DefaultConnectTimeout = TimeSpan.FromMilliseconds(200);

    // 接続だけして送信しないクライアントでサーバーが塞がれないための上限
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private CancellationTokenSource _cts;
    private Task _serverTask;
    private bool _disposed;

    private SingleInstanceGuard(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
    }

    internal string PipeName => _pipeName;

    // 最初のインスタンスなら Acquired と所有権を持つ guard を返す。
    // 既存インスタンス稼働中は AlreadyRunning、排他機構自体の確立失敗時は Failed を返す。
    public static SingleInstanceAcquireResult TryAcquire(string appName)
    {
        return TryAcquire(appName, Environment.UserName, GetCurrentGuiSessionId());
    }

    internal static SingleInstanceAcquireResult TryAcquire(
        string appName,
        string userName,
        string guiSessionId,
        Func<string, NamedWaitHandleOptions, (Mutex Mutex, bool CreatedNew)> mutexFactory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);

        var mutexName = BuildMutexName(appName, userName);
        var factory = mutexFactory ?? CreateUserMutex;

        Mutex mutex;
        bool createdNew;
        try
        {
            (mutex, createdNew) = factory(mutexName, UserExclusionMutexOptions);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException or WaitHandleCannotBeOpenedException)
        {
            Trace.TraceError($"SingleInstance: ユーザー単位排他Mutexの確立に失敗したため起動を中止します。{ex}");
            return new SingleInstanceAcquireResult(SingleInstanceAcquireStatus.Failed, null, ex);
        }

        if (!createdNew)
        {
            mutex.Dispose();
            return new SingleInstanceAcquireResult(SingleInstanceAcquireStatus.AlreadyRunning, null, null);
        }

        return new SingleInstanceAcquireResult(
            SingleInstanceAcquireStatus.Acquired,
            new SingleInstanceGuard(mutex, BuildPipeName(appName, userName, guiSessionId)),
            null);
    }

    private static (Mutex Mutex, bool CreatedNew) CreateUserMutex(string mutexName, NamedWaitHandleOptions options)
    {
        var mutex = new Mutex(true, mutexName, options, out var createdNew);
        return (mutex, createdNew);
    }

    // 起動済みのインスタンスへ前面化を要求する。送信できなければfalse（新しいウィンドウは作らない）
    public static bool RequestActivation(string appName)
    {
        return RequestActivation(
            appName,
            Environment.UserName,
            GetCurrentGuiSessionId(),
            DefaultRetryLimit,
            DefaultRetryInterval,
            DefaultConnectTimeout);
    }

    internal static bool RequestActivation(
        string appName,
        string userName,
        string guiSessionId,
        TimeSpan retryLimit,
        TimeSpan retryInterval,
        TimeSpan connectTimeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);

        var pipeName = BuildPipeName(appName, userName, guiSessionId);
        if (!IsCurrentPlatformPipePathWithinLimit(pipeName, out var actualBytes, out var maxBytes))
        {
            Trace.TraceError(
                $"SingleInstance: Unixドメインソケットのパス長（{actualBytes}バイト）が上限（{maxBytes}バイト）を超過しているため前面化要求を中止します。");
            return false;
        }

        var stopwatch = Stopwatch.StartNew();

        while (true)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
                client.Connect((int)Math.Max(1, connectTimeout.TotalMilliseconds));

                // 送信より前に権限を委譲し、先行側がActivate()する時点で有効にしておく
                ForegroundActivation.AllowServerToActivate(client);

                using var writer = new StreamWriter(client, Utf8NoBom);
                writer.WriteLine(ActivateCommand);
                return true;
            }
            catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException or SocketException)
            {
                Trace.TraceWarning($"SingleInstance: 前面化要求の送信に失敗しました。{ex.Message}");
            }

            if (stopwatch.Elapsed >= retryLimit)
            {
                Trace.TraceError("SingleInstance: 起動済みのインスタンスへ接続できなかったため、要求を諦めて終了します。");
                return false;
            }

            Thread.Sleep(retryInterval);
        }
    }

    // onActivateは待受スレッドから呼ばれる。UI操作は呼び出し側でUIスレッドへ渡すこと
    public void StartServer(Action onActivate)
    {
        ArgumentNullException.ThrowIfNull(onActivate);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_cts != null)
        {
            return;
        }

        if (!IsCurrentPlatformPipePathWithinLimit(_pipeName, out var actualBytes, out var maxBytes))
        {
            Trace.TraceError(
                $"SingleInstance: Unixドメインソケットのパス長（{actualBytes}バイト）が上限（{maxBytes}バイト）を超過しているためIPC待受を開始しません。");
            return;
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _serverTask = Task.Run(() => RunServerAsync(onActivate, token));
    }

    private async Task RunServerAsync(Action onActivate, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

                await server.WaitForConnectionAsync(token);

                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                readCts.CancelAfter(ReadTimeout);
                using var reader = new StreamReader(server, Utf8NoBom);
                var command = await reader.ReadLineAsync(readCts.Token);

                if (command == ActivateCommand)
                {
                    onActivate();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // IPCの失敗でアプリ全体を落とさない。短い待機後に待受を作り直す
                Trace.TraceError($"SingleInstance: 待受処理で例外が発生しました。{ex}");
                try
                {
                    await Task.Delay(DefaultRetryInterval, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_cts != null)
        {
            _cts.Cancel();
            try
            {
                _serverTask?.Wait(TimeSpan.FromSeconds(1));
            }
            catch (AggregateException ex)
            {
                Trace.TraceError($"SingleInstance: 待受の停止で例外が発生しました。{ex}");
            }

            _cts.Dispose();
            _cts = null;
        }

        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException ex)
        {
            Trace.TraceWarning($"SingleInstance: Mutex解放時に例外が発生しました。{ex.Message}");
        }
        finally
        {
            _mutex.Dispose();
        }
    }

    // 排他用Mutex名：ユーザー単位の短い固定長ハッシュ（Unixの共有名前空間衝突を回避する）
    internal static string BuildMutexName(string appName, string userName)
    {
        var normalizedUser = userName ?? string.Empty;
        var hash = ComputeShortHash($"mutex|{appName}|{normalizedUser}");
        return $"QB.SingleInstance.{hash}";
    }

    // 前面化IPC用パイプ名：ユーザー＋GUIセッション単位の短い固定長ハッシュ（macOS UDS 104バイト制限を回避する）
    internal static string BuildPipeName(string appName, string userName, string guiSessionId)
    {
        var normalizedUser = userName ?? string.Empty;
        var normalizedSession = string.IsNullOrWhiteSpace(guiSessionId) ? "default" : guiSessionId.Trim();
        var hash = ComputeShortHash($"pipe|{appName}|{normalizedUser}|{normalizedSession}");
        return $"qbsi-{hash}";
    }

    internal static string GetCurrentGuiSessionId()
    {
        return ResolveGuiSessionId(
            OperatingSystem.IsWindows(),
            OperatingSystem.IsLinux(),
            OperatingSystem.IsMacOS(),
            GetWindowsProcessSessionId,
            Environment.GetEnvironmentVariable);
    }

    private static int GetWindowsProcessSessionId()
    {
        if (Environment.ProcessId <= 0)
        {
            return 0;
        }

        using var currentProcess = Process.GetCurrentProcess();
        return currentProcess.SessionId;
    }

    internal static string ResolveGuiSessionId(
        bool isWindows,
        bool isLinux,
        bool isMacOS,
        Func<int> getProcessSessionId,
        Func<string, string> getEnvironmentVariable)
    {
        if (isWindows)
        {
            var processSessionId = getProcessSessionId();
            return $"win-{processSessionId.ToString(CultureInfo.InvariantCulture)}";
        }

        if (isLinux)
        {
            var xdgSessionId = getEnvironmentVariable("XDG_SESSION_ID");
            if (!string.IsNullOrWhiteSpace(xdgSessionId))
            {
                return $"xdg-{xdgSessionId.Trim()}";
            }

            var waylandDisplay = getEnvironmentVariable("WAYLAND_DISPLAY");
            if (!string.IsNullOrWhiteSpace(waylandDisplay))
            {
                return $"wayland-{waylandDisplay.Trim()}";
            }

            var x11Display = getEnvironmentVariable("DISPLAY");
            if (!string.IsNullOrWhiteSpace(x11Display))
            {
                return $"x11-{x11Display.Trim()}";
            }

            return "linux-default";
        }

        if (isMacOS)
        {
            return "macos-default";
        }

        return "default";
    }

    // .NETのUnix名前付きパイプ実装（{tempPath}/CoreFxPipe_{pipeName}）のNUL終端含むUTF-8バイト長を見積もる
    internal static int EstimateUnixDomainSocketPathByteCount(string tempPath, string pipeName)
    {
        var socketPath = Path.Combine(tempPath, $"CoreFxPipe_{pipeName}");
        return Utf8NoBom.GetByteCount(socketPath) + 1;
    }

    internal static bool IsUnixDomainSocketPathWithinLimit(string tempPath, string pipeName, int maxBytes, out int actualBytes)
    {
        actualBytes = EstimateUnixDomainSocketPathByteCount(tempPath, pipeName);
        return actualBytes <= maxBytes;
    }

    private static bool IsCurrentPlatformPipePathWithinLimit(string pipeName, out int actualBytes, out int maxBytes)
    {
        if (OperatingSystem.IsWindows())
        {
            actualBytes = 0;
            maxBytes = int.MaxValue;
            return true;
        }

        maxBytes = OperatingSystem.IsMacOS()
            ? MacOsUnixDomainSocketMaxBytes
            : LinuxUnixDomainSocketMaxBytes;
        return IsUnixDomainSocketPathWithinLimit(Path.GetTempPath(), pipeName, maxBytes, out actualBytes);
    }

    private static string ComputeShortHash(string input)
    {
        var bytes = SHA256.HashData(Utf8NoBom.GetBytes(input));
        return Convert.ToHexString(bytes.AsSpan(0, 8)).ToLowerInvariant();
    }
}
