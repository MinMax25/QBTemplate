using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using libQBAvalonia.ProgressServices;
using libQBAvalonia.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBTemplate.Class;
using QBTemplate.Class.Services;
using QBTemplate.Views;

namespace QBTemplate.ViewModels
{
    // 非同期処理と進捗表示の使い方を示すサンプルページ
    [DIUserControl<Page4>]
    public partial class Page4ViewModel : ViewModelBase
    {
        private readonly IProgressDialogService progressDialog;

        #region Fields

        // 1ステップあたりの待機時間(ミリ秒)。時間のかかる処理の代わり
        private const int StepDelayMilliseconds = 200;

        // 処理のステップ数
        [ObservableProperty]
        private int stepCount = 20;

        // 進捗(0〜100)
        [ObservableProperty]
        private int progress;

        // 処理の状態を示す文言
        [ObservableProperty]
        private string statusText = Resources.Sample_Status_Idle;

        #endregion

        #region ctor

        public Page4ViewModel(IDIContainer diContainer, IProgressDialogService progressDialog)
            : base(diContainer)
        {
            this.progressDialog = progressDialog;
        }

        #endregion

        #region Methods

        #region Command

        // 実行中はRunCommand自身が実行不可になり、IncludeCancelCommandによりRunCancelCommandが生成される
        [RelayCommand(IncludeCancelCommand = true)]
        private async Task RunAsync(CancellationToken cancellationToken)
        {
            Progress = 0;
            StatusText = Resources.Sample_Status_Running;

            try
            {
                for (var step = 1; step <= StepCount; step++)
                {
                    await Task.Delay(StepDelayMilliseconds, cancellationToken);
                    Progress = step * 100 / StepCount;
                }

                StatusText = Resources.Sample_Status_Completed;
            }
            catch (OperationCanceledException)
            {
                StatusText = Resources.Sample_Status_Canceled;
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
                StatusText = Resources.Sample_Status_Completed;
            }
            catch (OperationCanceledException) { StatusText = Resources.Sample_Status_Canceled; }
        }



        #endregion
    }
}