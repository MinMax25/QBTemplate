using libQBAvalonia.DialogServices;

namespace libQBAvalonia.Tests.Support;

// IDialogService の全10メンバーを満たすテスト用 Fake 実装。
// ViewModel やサービスの単体・Headless テストで OS 標準ダイアログやモーダル UI を差し替える用途で使用する。
public sealed class FakeDialogService : IDialogService
{
    public sealed record FileDialogCall(string? Title, string? Filter, string? Path, string? SuggestedFileName);

    public sealed record MessageCall(string Message, string? Title);

    public string? OpenFileResult { get; set; }

    public string? SaveFileResult { get; set; }

    public string? SelectFolderResult { get; set; }

    public bool? GenericDialogResult { get; set; } = true;

    public ThreeButtonDialogResult ThreeButtonResult { get; set; } = ThreeButtonDialogResult.First;

    public bool? WarningResult { get; set; } = true;

    public bool? ConfirmResult { get; set; } = true;

    public List<FileDialogCall> OpenFileCalls { get; } = [];

    public List<FileDialogCall> SaveFileCalls { get; } = [];

    public List<FileDialogCall> SelectFolderCalls { get; } = [];

    public List<GenericDialogOptions> GenericDialogCalls { get; } = [];

    public List<ThreeButtonDialogOptions> ThreeButtonDialogCalls { get; } = [];

    public List<MessageCall> InformationCalls { get; } = [];

    public List<MessageCall> AlertCalls { get; } = [];

    public List<MessageCall> ErrorCalls { get; } = [];

    public List<MessageCall> WarningCalls { get; } = [];

    public List<MessageCall> ConfirmCalls { get; } = [];

    public Task<string?> ShowOpenFileDialog(string? title, string? filter = "", string? path = "")
    {
        OpenFileCalls.Add(new FileDialogCall(title, filter, path, null));
        return Task.FromResult(OpenFileResult);
    }

    public Task<string?> ShowSaveFileDialog(string? title, string? filter = "", string? path = "", string? suggestedFileName = "")
    {
        SaveFileCalls.Add(new FileDialogCall(title, filter, path, suggestedFileName));
        return Task.FromResult(SaveFileResult);
    }

    public Task<string?> ShowSelectFolderDialog(string? title, string? path = "")
    {
        SelectFolderCalls.Add(new FileDialogCall(title, null, path, null));
        return Task.FromResult(SelectFolderResult);
    }

    public Task<bool?> ShowGenericDialogAsync(GenericDialogOptions options)
    {
        GenericDialogCalls.Add(options);
        return Task.FromResult(GenericDialogResult);
    }

    public Task<ThreeButtonDialogResult> ShowThreeButtonDialogAsync(ThreeButtonDialogOptions options)
    {
        ThreeButtonDialogCalls.Add(options);
        return Task.FromResult(ThreeButtonResult);
    }

    public Task ShowInformationAsync(string message, string? title = null)
    {
        InformationCalls.Add(new MessageCall(message, title));
        return Task.CompletedTask;
    }

    public Task ShowAlertAsync(string message, string? title = null)
    {
        AlertCalls.Add(new MessageCall(message, title));
        return Task.CompletedTask;
    }

    public Task ShowErrorAsync(string message, string? title = null)
    {
        ErrorCalls.Add(new MessageCall(message, title));
        return Task.CompletedTask;
    }

    public Task<bool?> ShowWarningAsync(string message, string? title = null)
    {
        WarningCalls.Add(new MessageCall(message, title));
        return Task.FromResult(WarningResult);
    }

    public Task<bool?> ShowConfirmAsync(string message, string? title = null)
    {
        ConfirmCalls.Add(new MessageCall(message, title));
        return Task.FromResult(ConfirmResult);
    }
}
