using System.Diagnostics;
using QBTemplate;
using QBTemplate.Utilities;
using Xunit;

namespace libQBAvalonia.Tests;

public sealed class SingleInstanceGuardTests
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

    [Fact]
    public void TryAcquire_SameAppAndUser_SecondAttemptReturnsAlreadyRunningAndReleasesAfterDispose()
    {
        var appName = $"QBTemplateTest_{Guid.NewGuid():N}";

        var first = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, first.Status);
        Assert.NotNull(first.Guard);
        Assert.Null(first.Error);

        using (first.Guard)
        {
            // 同一ユーザー・別GUIセッションであっても排他はユーザー単位のため起動を拒否する
            var second = SingleInstanceGuard.TryAcquire(appName, "userA", "session2");
            Assert.Equal(SingleInstanceAcquireStatus.AlreadyRunning, second.Status);
            Assert.Null(second.Guard);
            Assert.Null(second.Error);
        }

        // 解放後は再取得できる
        var reacquired = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, reacquired.Status);
        Assert.NotNull(reacquired.Guard);
        reacquired.Guard.Dispose();
    }

    [Fact]
    public void TryAcquire_WhenUserMutexCreationIsDenied_ReturnsFailedWithoutFallbackToSessionScope()
    {
        var appName = $"QBTemplateDenied_{Guid.NewGuid():N}";
        var callCount = 0;

        using var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            var result = SingleInstanceGuard.TryAcquire(
                appName,
                "userA",
                "session1",
                mutexFactory: (_, options) =>
                {
                    callCount++;
                    Assert.True(options.CurrentUserOnly);
                    Assert.False(options.CurrentSessionOnly);
                    throw new UnauthorizedAccessException("Global mutex creation denied");
                });

            // フォールバック再試行を行わず 1 回で Failed を返すこと
            Assert.Equal(1, callCount);
            Assert.Equal(SingleInstanceAcquireStatus.Failed, result.Status);
            Assert.Null(result.Guard);
            Assert.IsType<UnauthorizedAccessException>(result.Error);
            Assert.Contains(listener.Messages, m => m.Contains("Global mutex creation denied", StringComparison.Ordinal));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Fact]
    public void RunSingleInstanceStartup_WhenLockEstablishmentFails_AbortsStartupWithoutLaunchingAppOrActivating()
    {
        var activationRequested = false;
        var appStarted = false;
        string? reportedApp = null;
        Exception? reportedError = null;
        var expectedError = new UnauthorizedAccessException("denied");

        var exitCode = Program.RunSingleInstanceStartup(
            "TestApp",
            _ => new SingleInstanceAcquireResult(SingleInstanceAcquireStatus.Failed, null, expectedError),
            _ =>
            {
                activationRequested = true;
                return true;
            },
            (app, err) =>
            {
                reportedApp = app;
                reportedError = err;
            },
            _ => appStarted = true);

        Assert.Equal(1, exitCode);
        Assert.False(appStarted);
        Assert.False(activationRequested);
        Assert.Equal("TestApp", reportedApp);
        Assert.Same(expectedError, reportedError);
    }

    [Fact]
    public void RunSingleInstanceStartup_WhenAlreadyRunning_RequestsActivationWithoutLaunchingApp()
    {
        var activationRequested = false;
        var appStarted = false;
        var failureReported = false;

        var exitCode = Program.RunSingleInstanceStartup(
            "TestApp",
            _ => new SingleInstanceAcquireResult(SingleInstanceAcquireStatus.AlreadyRunning, null, null),
            _ =>
            {
                activationRequested = true;
                return true;
            },
            (_, _) => failureReported = true,
            _ => appStarted = true);

        Assert.Equal(0, exitCode);
        Assert.True(activationRequested);
        Assert.False(appStarted);
        Assert.False(failureReported);
    }

    [Fact]
    public async Task RequestActivation_SameUserAndSameGuiSession_InvokesServerCallback()
    {
        var appName = $"QBTemplateTest_{Guid.NewGuid():N}";
        var acquired = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, acquired.Status);
        using var guard = acquired.Guard;
        Assert.NotNull(guard);

        var activated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        guard.StartServer(() => activated.TrySetResult());

        var sent = SingleInstanceGuard.RequestActivation(
            appName,
            "userA",
            "session1",
            retryLimit: TimeSpan.FromSeconds(2),
            retryInterval: TimeSpan.FromMilliseconds(50),
            connectTimeout: TimeSpan.FromMilliseconds(200));

        Assert.True(sent);
        await activated.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void RequestActivation_DifferentGuiSession_ReturnsFalseWithoutActivatingOtherSession()
    {
        var appName = $"QBTemplateTest_{Guid.NewGuid():N}";
        var acquired = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, acquired.Status);
        using var guard = acquired.Guard;
        Assert.NotNull(guard);

        var activated = false;
        guard.StartServer(() => activated = true);

        var sent = SingleInstanceGuard.RequestActivation(
            appName,
            "userA",
            "session2",
            retryLimit: TimeSpan.FromMilliseconds(150),
            retryInterval: TimeSpan.FromMilliseconds(30),
            connectTimeout: TimeSpan.FromMilliseconds(50));

        Assert.False(sent);
        Assert.False(activated);
    }

    [Fact]
    public void RequestActivation_NoRunningServer_ReturnsFalseAfterRetryLimit()
    {
        var appName = $"QBTemplateNoServer_{Guid.NewGuid():N}";

        var sent = SingleInstanceGuard.RequestActivation(
            appName,
            "userA",
            "session1",
            retryLimit: TimeSpan.FromMilliseconds(120),
            retryInterval: TimeSpan.FromMilliseconds(30),
            connectTimeout: TimeSpan.FromMilliseconds(40));

        Assert.False(sent);
    }

    [Fact]
    public void Dispose_IsIdempotent_AndPreventsStartingServerAfterDispose()
    {
        var appName = $"QBTemplateDispose_{Guid.NewGuid():N}";
        var acquired = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, acquired.Status);
        var guard = acquired.Guard;
        Assert.NotNull(guard);

        guard.StartServer(() => { });
        guard.Dispose();
        guard.Dispose();

        Assert.Throws<ObjectDisposedException>(() => guard.StartServer(() => { }));
    }

    [Fact]
    public void BuildNames_SeparatesUserExclusionFromGuiSessionActivation()
    {
        var mutexSession1 = SingleInstanceGuard.BuildMutexName("MyApp", "alice");
        var mutexSession2 = SingleInstanceGuard.BuildMutexName("MyApp", "alice");
        var mutexOtherUser = SingleInstanceGuard.BuildMutexName("MyApp", "bob");

        Assert.Equal(mutexSession1, mutexSession2);
        Assert.NotEqual(mutexSession1, mutexOtherUser);

        var pipeSession1 = SingleInstanceGuard.BuildPipeName("MyApp", "alice", "xdg-2");
        var pipeSession2 = SingleInstanceGuard.BuildPipeName("MyApp", "alice", "xdg-3");
        var pipeOtherUser = SingleInstanceGuard.BuildPipeName("MyApp", "bob", "xdg-2");

        Assert.NotEqual(pipeSession1, pipeSession2);
        Assert.NotEqual(pipeSession1, pipeOtherUser);
    }

    [Fact]
    public void ResolveGuiSessionId_UsesExpectedStrategyPerOs()
    {
        static int ThrowIfCalledOnNonWindows() =>
            throw new InvalidOperationException("Process.SessionId must not be evaluated on non-Windows platforms.");

        // Windows は WTS SessionId を使用
        Assert.Equal("win-2", SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: true, isLinux: false, isMacOS: false, getProcessSessionId: () => 2, _ => "ignored"));

        // Linux は POSIX Process.SessionId を評価せず XDG_SESSION_ID > WAYLAND_DISPLAY > DISPLAY > fallback の順で解決
        Assert.Equal("xdg-42", SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: true, isMacOS: false, getProcessSessionId: ThrowIfCalledOnNonWindows,
            name => name switch
            {
                "XDG_SESSION_ID" => "42",
                "WAYLAND_DISPLAY" => "wayland-0",
                "DISPLAY" => ":0",
                _ => null,
            }));

        Assert.Equal("wayland-wayland-0", SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: true, isMacOS: false, getProcessSessionId: ThrowIfCalledOnNonWindows,
            name => name switch
            {
                "WAYLAND_DISPLAY" => "wayland-0",
                "DISPLAY" => ":0",
                _ => null,
            }));

        Assert.Equal("x11-:0", SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: true, isMacOS: false, getProcessSessionId: ThrowIfCalledOnNonWindows,
            name => name == "DISPLAY" ? ":0" : null));

        Assert.Equal("linux-default", SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: true, isMacOS: false, getProcessSessionId: ThrowIfCalledOnNonWindows, _ => null));

        // macOS は POSIX Process.SessionId を評価せず同一ユーザー内で共通識別子を返す
        var macTerminal1 = SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: false, isMacOS: true, getProcessSessionId: ThrowIfCalledOnNonWindows, _ => null);
        var macLauncher = SingleInstanceGuard.ResolveGuiSessionId(
            isWindows: false, isLinux: false, isMacOS: true, getProcessSessionId: ThrowIfCalledOnNonWindows, _ => null);
        Assert.Equal("macos-default", macTerminal1);
        Assert.Equal(macTerminal1, macLauncher);
    }

    [Fact]
    public void UserExclusionMutexOptions_EnforcesCurrentUserCrossSessionScope()
    {
        Assert.True(SingleInstanceGuard.UserExclusionMutexOptions.CurrentUserOnly);
        Assert.False(SingleInstanceGuard.UserExclusionMutexOptions.CurrentSessionOnly);
    }

    [Fact]
    public void TryAcquire_UsesGlobalNamespaceOnWindowsForCrossSessionUserExclusion()
    {
        var appName = $"QBTemplateScope_{Guid.NewGuid():N}";
        var mutexName = SingleInstanceGuard.BuildMutexName(appName, "userA");

        var acquired = SingleInstanceGuard.TryAcquire(appName, "userA", "session1");
        Assert.Equal(SingleInstanceAcquireStatus.Acquired, acquired.Status);
        using var guard = acquired.Guard;
        Assert.NotNull(guard);

        Assert.True(Mutex.TryOpenExisting(mutexName, SingleInstanceGuard.UserExclusionMutexOptions, out var openedWithOptions));
        openedWithOptions?.Dispose();

        if (OperatingSystem.IsWindows())
        {
            // CurrentSessionOnly = false により Windows では Local\ ではなく Global\ に作成されることを確認
            Assert.False(Mutex.TryOpenExisting($"Local\\{mutexName}", out var localOpened));
            localOpened?.Dispose();

            Assert.True(Mutex.TryOpenExisting($"Global\\{mutexName}", out var globalOpened));
            globalOpened?.Dispose();
        }
    }

    [Fact]
    public void BuildPipeName_StaysWellWithinMacOsUnixDomainSocketLimit()
    {
        var longAppName = new string('A', 120);
        var longUserName = new string('u', 64);
        var pipeName = SingleInstanceGuard.BuildPipeName(longAppName, longUserName, "wayland-very-long-session-identifier");

        // 典型的な macOS の TMPDIR (/var/folders/xx/xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx/T/) を想定しても 104 バイト未満
        const string typicalMacOsTempDir = "/var/folders/ab/cdefghijklmnopqrstuvwxyz012345/T/";
        Assert.Equal(21, pipeName.Length);
        Assert.True(
            SingleInstanceGuard.IsUnixDomainSocketPathWithinLimit(
                typicalMacOsTempDir,
                pipeName,
                SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes,
                out var byteCount),
            $"UDS path byte count {byteCount} exceeds macOS limit {SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes}.");
    }

    [Fact]
    public void IsUnixDomainSocketPathWithinLimit_DetectsLongAndNonAsciiTempPaths()
    {
        var pipeName = SingleInstanceGuard.BuildPipeName("MyApp", "alice", "macos-default");

        // 長すぎる TMPDIR は上限超過として検知する
        var tooLongTempDir = "/var/folders/" + new string('x', 80) + "/T/";
        Assert.False(
            SingleInstanceGuard.IsUnixDomainSocketPathWithinLimit(
                tooLongTempDir,
                pipeName,
                SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes,
                out var longBytes));
        Assert.True(longBytes > SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes);

        // 非 ASCII（マルチバイト UTF-8）を含む TMPDIR は文字数ではなく UTF-8 バイト長で判定する
        var nonAsciiTempDir = "/tmp/" + new string('あ', 25) + "/";
        Assert.True(nonAsciiTempDir.Length + $"CoreFxPipe_{pipeName}".Length < SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes);
        Assert.False(
            SingleInstanceGuard.IsUnixDomainSocketPathWithinLimit(
                nonAsciiTempDir,
                pipeName,
                SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes,
                out var nonAsciiBytes));
        Assert.True(nonAsciiBytes > SingleInstanceGuard.MacOsUnixDomainSocketMaxBytes);
    }
}
