using Avalonia.Headless;

namespace QBTemplate.Tests;

internal static class HeadlessTestSession
{
    public static readonly Lazy<HeadlessUnitTestSession> Instance =
        new(() => HeadlessUnitTestSession.StartNew(typeof(QBTemplate.App)));
}
