namespace QBTemplate.Models;

// 終了時に検出した設定保存の失敗。最新の1件だけを保存し、次回起動時に通知する
public sealed class ShutdownErrorRecord
{
    public DateTimeOffset OccurredAt { get; set; }

    // 保存できなかったファイル
    public string FilePath { get; set; } = "";

    // 通知に表示する原因
    public string Reason { get; set; } = "";

    // 診断用の例外全体
    public string ExceptionDetail { get; set; } = "";
}
