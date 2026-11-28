using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Avalonia.Logging;

namespace libQBAvalonia.Tests.Support;

// Avalonia の LogArea.Binding（Warning 以上）を捕捉し、テスト終了時に Logger.Sink を確実に復元する支援クラス。
// 名前付きメッセージテンプレート（例: "Error in binding to '{Target}'.'{Property}': '{Message}'"）を
// string.Format の FormatException を起こさずに展開する。
// Logger.Sink はプロセス全体で共有される静的状態であるため、SemaphoreSlim で差し替え・復元を直列化する。
public sealed class BindingLogCaptureSink : ILogSink, IDisposable
{
    private static readonly SemaphoreSlim SinkGate = new(1, 1);
    private static readonly Regex NamedPlaceholder = new(@"\{[^{}]+\}", RegexOptions.Compiled);

    private readonly ILogSink? _previousSink;
    private readonly ConcurrentQueue<string> _errors = new();
    private int _disposed;

    private BindingLogCaptureSink(ILogSink? previousSink)
    {
        _previousSink = previousSink;
    }

    public IReadOnlyList<string> Errors => _errors.ToArray();

    public static BindingLogCaptureSink BeginCapture()
    {
        SinkGate.Wait();
        try
        {
            var previous = Logger.Sink;
            var capture = new BindingLogCaptureSink(previous);
            Logger.Sink = capture;
            return capture;
        }
        catch
        {
            SinkGate.Release();
            throw;
        }
    }

    public bool IsEnabled(LogEventLevel level, string area)
    {
        return IsBindingWarningOrError(level, area)
            || (_previousSink?.IsEnabled(level, area) ?? false);
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        if (IsBindingWarningOrError(level, area))
        {
            _errors.Enqueue(messageTemplate);
        }

        _previousSink?.Log(level, area, source, messageTemplate);
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsBindingWarningOrError(level, area))
        {
            _errors.Enqueue(FormatTemplate(messageTemplate, propertyValues));
        }

        _previousSink?.Log(level, area, source, messageTemplate, propertyValues);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            Logger.Sink = _previousSink;
        }
        finally
        {
            SinkGate.Release();
        }
    }

    internal static string FormatTemplate(string messageTemplate, params object?[]? propertyValues)
    {
        if (string.IsNullOrEmpty(messageTemplate) || propertyValues == null || propertyValues.Length == 0)
        {
            return messageTemplate ?? string.Empty;
        }

        var valueIndex = 0;
        var formatted = NamedPlaceholder.Replace(messageTemplate, match =>
        {
            if (valueIndex < propertyValues.Length)
            {
                return propertyValues[valueIndex++]?.ToString() ?? "null";
            }

            return match.Value;
        });

        if (valueIndex < propertyValues.Length)
        {
            var remaining = string.Join(", ", propertyValues.Skip(valueIndex).Select(v => v?.ToString() ?? "null"));
            return $"{formatted} [{remaining}]";
        }

        return formatted;
    }

    private static bool IsBindingWarningOrError(LogEventLevel level, string area)
    {
        return area == LogArea.Binding && level >= LogEventLevel.Warning;
    }
}
