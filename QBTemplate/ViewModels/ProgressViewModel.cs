using System.ComponentModel;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using libQBAvalonia.ProgressServices;
using libQBAvalonia.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Contracts.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIPage<Progress>]
public partial class ProgressViewModel : ViewModelBase
{
    private readonly IProgressDialogService progressDialog;

    #region Fields

    private const int StepDelayMilliseconds = 200;

    [ObservableProperty]
    private int stepCount = 20;

    [ObservableProperty]
    private int progress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private string statusKey = nameof(Resources.Sample_Status_Idle);

    public string StatusText => LocalizationManager.Instance[$"QBTemplate.Resources.{StatusKey}"]
        ?? QBTemplate.Resources.ResourceManager.GetString(StatusKey)
        ?? string.Empty;

    #endregion

    #region ctor

    public ProgressViewModel(IProgressDialogService progressDialog)
    {
        this.progressDialog = progressDialog;
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    #endregion

    #region Methods

    #region Command

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        Progress = 0;
        StatusKey = nameof(Resources.Sample_Status_Running);

        try
        {
            for (var step = 1; step <= StepCount; step++)
            {
                await Task.Delay(StepDelayMilliseconds, cancellationToken);
                Progress = step * 100 / StepCount;
            }

            StatusKey = nameof(Resources.Sample_Status_Completed);
        }
        catch (OperationCanceledException)
        {
            StatusKey = nameof(Resources.Sample_Status_Canceled);
        }
    }

    #endregion

    [RelayCommand]
    private async Task ShowProgressAsync(string mode)
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) return;
        bool modal = mode.StartsWith("Modal", StringComparison.Ordinal);
        bool indeterminate = mode.EndsWith("Indeterminate", StringComparison.Ordinal);
        var text = LocalizationManager.Instance;
        var workingText = text.Require(() => Resources.Sample_ProgressSubMessage);
        var options = new ProgressOptions
        {
            Presentation = modal ? ProgressPresentation.Modal : ProgressPresentation.Overlay,
            Title = modal ? text.Require(() => Resources.Sample_ModalProgress) : text.Require(() => Resources.Sample_OverlayProgress),
            Message = text.Require(() => Resources.Sample_ProgressMessage),
            SubMessage = workingText,
            IsIndeterminate = indeterminate,
            CanCancel = true,
            CancellingText = text.Require(() => Resources.Sample_Cancelling)
        };
        try
        {
            await progressDialog.RunAsync(owner, options, async (progress, token) =>
            {
                for (var step = 1; step <= 20; step++)
                {
                    await Task.Delay(StepDelayMilliseconds, token);
                    progress.Report(new ProgressUpdate(Percent: step * 5, SubMessage: $"{workingText} {step}/20"));
                }
            });
            StatusKey = nameof(Resources.Sample_Status_Completed);
        }
        catch (OperationCanceledException) { StatusKey = nameof(Resources.Sample_Status_Canceled); }
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(StatusText));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        }

        base.Dispose(disposing);
    }

    #endregion
}
