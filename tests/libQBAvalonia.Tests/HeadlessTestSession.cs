using Avalonia.Headless;

namespace libQBAvalonia.Tests;

// ヘッドレスセッションはプロセス内で1つだけ作り、全テストで共有する
internal static class HeadlessTestSession
{
    public static readonly Lazy<HeadlessUnitTestSession> Instance =
        new(() => HeadlessUnitTestSession.StartNew(typeof(QBTemplate.App)));
}
