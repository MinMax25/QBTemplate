namespace libQBAvalonia.Tests.Support;

// ファイル I/O・削除テスト用の一時隔離ルート（isolationRoot/target）を提供する。
// target の外にある兄弟ファイル（sentinel）への副作用がないことを前後スナップショット比較で検証できる。
public sealed class IsolatedTestDirectory : IDisposable
{
    public string IsolationRoot { get; }

    public string TargetDirectory { get; }

    public IsolatedTestDirectory(string prefix = "QBIoTests")
    {
        IsolationRoot = Path.Combine(Path.GetTempPath(), prefix, Guid.NewGuid().ToString("N"));
        TargetDirectory = Path.Combine(IsolationRoot, "target");
        Directory.CreateDirectory(TargetDirectory);
    }

    public string CreateOutsideFile(string relativePath, string content)
    {
        var fullPath = Path.Combine(IsolationRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    public string CreateTargetFile(string relativePath, string content)
    {
        var fullPath = Path.Combine(TargetDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return fullPath;
    }

    // TargetDirectory 以外の全ファイルと内容のスナップショットを取得する
    public IReadOnlyDictionary<string, byte[]> CaptureOutsideSnapshot()
    {
        var targetPrefix = Path.GetFullPath(TargetDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        var snapshot = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(IsolationRoot, "*", SearchOption.AllDirectories))
        {
            var fullPath = Path.GetFullPath(file);
            if (fullPath.StartsWith(targetPrefix, comparison))
            {
                continue;
            }

            var relative = Path.GetRelativePath(IsolationRoot, fullPath);
            snapshot[relative] = File.ReadAllBytes(fullPath);
        }

        return snapshot;
    }

    public static bool SnapshotsEqual(
        IReadOnlyDictionary<string, byte[]> before,
        IReadOnlyDictionary<string, byte[]> after)
    {
        if (before.Count != after.Count)
        {
            return false;
        }

        foreach (var pair in before)
        {
            if (!after.TryGetValue(pair.Key, out var afterBytes) || !pair.Value.AsSpan().SequenceEqual(afterBytes))
            {
                return false;
            }
        }

        return true;
    }

    public void Dispose()
    {
        if (Directory.Exists(IsolationRoot))
        {
            Directory.Delete(IsolationRoot, recursive: true);
        }
    }
}
