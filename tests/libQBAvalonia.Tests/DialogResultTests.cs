using Avalonia.Controls;
using Avalonia.Input;
using libQBAvalonia.DialogServices;
using Xunit;

namespace libQBAvalonia.Tests;

public class DialogResultTests
{
    [Theory]
    [InlineData(DialogType.Information, true)]
    [InlineData(DialogType.Alert, true)]
    [InlineData(DialogType.Warning, false)]
    [InlineData(DialogType.Error, true)]
    [InlineData(DialogType.Confirm, false)]
    public async Task StandardDismissalUsesTheSpecifiedResult(DialogType type, bool expected)
    {
        var vm = new GenericDialogViewModel { CloseResult = DialogService.StandardCloseResult(type) };
        vm.Dismiss();
        Assert.Equal(expected, await vm.CompletionSource.Task);
    }

    [Fact]
    public async Task CustomOptionsDismissSafelyAndCannotOverrideAnExistingResult()
    {
        var vm = new GenericDialogViewModel();
        vm.Dismiss();
        vm.OkCommand.Execute(null);
        Assert.False(await vm.CompletionSource.Task);
    }

    [Fact]
    public async Task ExplicitCancelRemainsFalseForWarning()
    {
        var vm = new GenericDialogViewModel { CloseResult = DialogService.StandardCloseResult(DialogType.Warning) };
        vm.CancelCommand.Execute(null);
        vm.Dismiss();
        Assert.False(await vm.CompletionSource.Task);
    }

    [Theory]
    [InlineData(ThreeButtonDialogResult.First)]
    [InlineData(ThreeButtonDialogResult.Second)]
    [InlineData(ThreeButtonDialogResult.Third)]
    [InlineData(null)]
    public async Task ThreeButtonDialogPreservesChoiceAndTreatsDismissalAsThird(ThreeButtonDialogResult? choice)
    {
        var vm = new GenericDialogViewModel();
        vm.ConfigureThreeButtons(new ThreeButtonDialogOptions
        {
            ButtonOrder = [ThreeButtonDialogResult.Second, ThreeButtonDialogResult.First, ThreeButtonDialogResult.Third],
            DefaultButton = ThreeButtonDialogResult.First
        });

        Assert.Equal(1, vm.FirstButtonColumn);
        Assert.True(vm.FirstButtonIsDefault);
        switch (choice)
        {
            case ThreeButtonDialogResult.First:
                vm.OkCommand.Execute(null);
                break;
            case ThreeButtonDialogResult.Second:
                vm.CancelCommand.Execute(null);
                break;
            case ThreeButtonDialogResult.Third:
                vm.ThirdCommand.Execute(null);
                break;
            default:
                vm.Dismiss();
                break;
        }

        Assert.Equal(choice ?? ThreeButtonDialogResult.Third, await vm.ThreeButtonCompletionSource.Task);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EscapeAndWindowCloseDismissTheHostedDialog(bool pressEscape)
    {
        var result = await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var owner = new Window();
            owner.Show();
            try
            {
                var vm = new GenericDialogViewModel();
                vm.ConfigureThreeButtons(new ThreeButtonDialogOptions());
                _ = DialogService.ShowDialogAsync(owner, vm);
                var dialog = Assert.IsType<GenericDialog>(Assert.Single(owner.OwnedWindows));

                if (pressEscape)
                {
                    dialog.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
                }
                else
                {
                    dialog.Close();
                }

                Assert.True(vm.ThreeButtonCompletionSource.Task.IsCompletedSuccessfully);
                if (dialog.IsVisible)
                {
                    dialog.Close();
                }

                return vm.ThreeButtonCompletionSource.Task;
            }
            finally
            {
                owner.Close();
            }
        }, CancellationToken.None);
        Assert.Equal(ThreeButtonDialogResult.Third, result);
    }
}
