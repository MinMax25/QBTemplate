using libQBAvalonia.DialogServices;

namespace QBTemplate.Models;

// 起動時の通知の内容。パスは本文へ埋め込まず、見出し付きの一覧として表示する
public sealed record NoticeContent(string Message, IReadOnlyList<DialogPathItem> Paths);
