using libQBAvalonia.Tests.Support;
using Xunit;

namespace libQBAvalonia.Tests.Templates;

// ファイル I/O・出力境界・安全削除テストの雛形。
// ここでは隔離ヘルパー（IsolatedTestDirectory）自身の動作を検証する。
// 製品固有のファイル出力／削除機能を実装した際は、下部のコメント例（TODO）を参考に
// 実処理を呼び出す境界値テストを有効化すること（未実装機能に対する空 PASS テストは禁止）。
public sealed class IoBoundaryTestTemplate
{
    [Fact]
    public void IsolatedTestDirectory_DetectsChangesOutsideTargetAndPreservesSentinel()
    {
        using var isolated = new IsolatedTestDirectory("QBIoBoundaryTemplate");
        var sentinelPath = isolated.CreateOutsideFile("sentinel.txt", "do-not-touch");
        var beforeOutside = isolated.CaptureOutsideSnapshot();

        // target 配下の操作は outside スナップショットへ影響しないこと
        var outputPath = isolated.CreateTargetFile("output.txt", "expected-data");
        Assert.True(File.Exists(outputPath));
        Assert.True(IsolatedTestDirectory.SnapshotsEqual(beforeOutside, isolated.CaptureOutsideSnapshot()));

        // target 外が変更された場合はスナップショット比較で確実に検知できること
        File.WriteAllText(sentinelPath, "modified");
        Assert.False(IsolatedTestDirectory.SnapshotsEqual(beforeOutside, isolated.CaptureOutsideSnapshot()));
    }

    /*
    // TODO: 製品固有のファイル出力／削除機能を実装した際に以下を参考に有効化してください。
    // 1. パス境界脱出（"../escape.txt", 絶対パス, リパースポイント等）の拒否確認
    // 2. 禁止文字（'<', '>', ':', '"', '|', '?', '*' 等）および予約名（CON, PRN, AUX, NUL, COM1, LPT1 等）のサニタイズ確認
    // 3. target 外の既存ファイル（sentinel）が削除・変更されないこと（CaptureOutsideSnapshot 前後比較）
    // 4. 失敗時に UI へローカライズ済み文言のみを返し、生の ex.Message を漏らさないこと（FakeDialogService + Trace 検証）
    //
    // [Fact]
    // public void Export_RejectsPathTraversalAndLeavesOutsideSentinelUntouched()
    // {
    //     using var isolated = new IsolatedTestDirectory("MyProductIoTests");
    //     isolated.CreateOutsideFile("sentinel.txt", "keep");
    //     var beforeOutside = isolated.CaptureOutsideSnapshot();
    //
    //     // Act: 製品の出力処理へ境界外パスを渡す
    //     // Assert: 例外または拒否結果を確認し、target 外スナップショット不変を確認
    //     Assert.True(IsolatedTestDirectory.SnapshotsEqual(beforeOutside, isolated.CaptureOutsideSnapshot()));
    // }
    */
}
