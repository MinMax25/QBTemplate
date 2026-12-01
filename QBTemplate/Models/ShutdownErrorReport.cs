namespace QBTemplate.Models;

// 保存されていた記録の読込結果。Recordがnullなら内容を読み取れなかったことを表す。
// BackupPathは、ストアが不正な原本を退避した場合の退避先
public sealed record ShutdownErrorReport(ShutdownErrorRecord Record, string BackupPath = null);
