using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using libQBAvalonia.Localization;
using libQBAvalonia.Tests.Support;
using Xunit;
using QBTemplate.ViewModels;

namespace libQBAvalonia.Tests;

public class LanguageSelectorBindingTests
{
    private static Lazy<HeadlessUnitTestSession> Session => HeadlessTestSession.Instance;

    [Fact]
    public void LanguageInfo_IsSelectable_AndTheGroupHeaderIsNot()
    {
        var info = new LanguageInfo { Code = "en-US", DisplayName = "English", IsBuiltIn = true };

        Assert.True(info.IsSelectable);
        Assert.False(LanguageGroupHeaderItem.BuiltIn.IsSelectable);
        Assert.False(LanguageGroupHeaderItem.LanguagePacks.IsSelectable);
    }

    [Fact]
    public async Task ComboBoxItems_BindIsSelectableWithoutErrors_AndOnlyHeadersAreDisabled()
    {
        await Session.Value.Dispatch(() =>
        {
            using var capture = BindingLogCaptureSink.BeginCapture();

            object[] items =
            [
                LanguageGroupHeaderItem.BuiltIn,
                new LanguageInfo { Code = "ja-JP", DisplayName = "日本語", IsBuiltIn = true },
                new LanguageInfo { Code = "en-US", DisplayName = "English", IsBuiltIn = true },
                LanguageGroupHeaderItem.LanguagePacks,
                new LanguageInfo { Code = "de-DE", DisplayName = "Deutsch", IsBuiltIn = false },
            ];

            var comboBox = new ComboBox { ItemsSource = items };
            var style = new Style(x => x.OfType<ComboBoxItem>());
            style.Setters.Add(new Setter(InputElement.IsEnabledProperty, new Binding("IsSelectable")));
            comboBox.Styles.Add(style);

            var window = new Window { Content = comboBox };
            window.Show();
            try
            {
                comboBox.IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();

                for (var i = 0; i < items.Length; i++)
                {
                    var container = Assert.IsType<ComboBoxItem>(comboBox.ContainerFromIndex(i));
                    Assert.Equal(items[i] is LanguageInfo, container.IsEnabled);
                }

                Assert.Empty(capture.Errors);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }
}
