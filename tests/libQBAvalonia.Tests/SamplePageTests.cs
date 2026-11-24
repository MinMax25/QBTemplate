using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Models;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using Xunit;

namespace libQBAvalonia.Tests;

public class SamplePageTests
{
    [Fact]
    public async Task InputAndButtonBindingsUseValidationAndCommandState()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            using var input = new TextInputViewModel();
            var buttons = new ButtonsViewModel();
            var inputView = new TextInput(input);
            var buttonsView = new Buttons(buttons);
            var panel = new StackPanel { Children = { inputView, buttonsView } };
            var window = new Window { Content = panel };
            window.Show();

            try
            {
                var name = inputView.GetLogicalDescendants().OfType<TextBox>().First();
                Assert.True(input.HasErrors);
                name.Text = "Example";
                Assert.Equal("Example", input.Name);
                Assert.False(input.HasErrors);
                name.Text = "";
                Assert.True(input.HasErrors);

                Assert.False(buttons.CountCommand.CanExecute(null));
                Assert.False(buttons.ClearCommand.CanExecute(null));
                var toggle = buttonsView.GetLogicalDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().Single();
                toggle.IsChecked = true;
                Assert.True(buttons.CountCommand.CanExecute(null));
                buttons.CountCommand.Execute(null);
                Assert.Equal(1, buttons.CountValue);
                Assert.True(buttons.ClearCommand.CanExecute(null));
                buttons.ClearCommand.Execute(null);
                Assert.Equal(0, buttons.CountValue);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task AllPageViewsCanBeHosted()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            UserControl[] pages = [new TextInput(), new Selection(), new Buttons(), new Collections(),
                new Layout(), new Dialogs(), new QBTemplate.Views.Progress(), new SettingPage()];
            var window = new Window();
            window.Show();
            try
            {
                foreach (var page in pages)
                {
                    window.Content = page;
                    window.UpdateLayout();
                    Assert.NotNull(page.Content);
                    Assert.True(page.Bounds.Width > 0);
                }
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task SelectionAndCollectionsBindTheirControlsAndKeepGridGroupsWhenSorted()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            using var selection = new SelectionViewModel();
            using var collections = new CollectionsViewModel();
            var selectionView = new Selection(selection);
            var collectionsView = new Collections(collections);
            var window = new Window { Content = selectionView };
            window.Show();

            try
            {
                var combo = selectionView.GetLogicalDescendants().OfType<ComboBox>().Single();
                var check = selectionView.GetLogicalDescendants().OfType<CheckBox>().Single();
                var slider = selectionView.GetLogicalDescendants().OfType<Slider>().Single();
                combo.SelectedIndex = 1;
                check.IsChecked = true;
                slider.Value = 42;
                Assert.Equal(1, selection.SelectedOption);
                Assert.True(selection.IsOptionEnabled);
                Assert.Equal(42, selection.Volume);

                window.Content = collectionsView;
                window.UpdateLayout();
                var list = collectionsView.GetLogicalDescendants().OfType<ListBox>().Single();
                var grid = collectionsView.GetLogicalDescendants().OfType<DataGrid>().Single();
                list.SelectedIndex = 0;
                grid.SelectedItem = collections.Items[1];
                Assert.Same(collections.Items[0], collections.SelectedListItem);
                Assert.Same(collections.Items[1], collections.SelectedItem);
                Assert.True(grid.CanUserSortColumns);

                collections.Items[0].Name = "Zulu";
                collections.Items[1].Name = "Alpha";
                collections.ItemsView.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(CollectionsViewModel.SampleItem.Name)));
                Assert.Equal(3, collections.ItemsView.Groups!.Count);
                Assert.Same(collections.Items[1], collections.ItemsView.GetItemAt(0));
                collections.FilterText = "Alpha";
                Assert.Same(collections.Items[1], Assert.Single(collections.ItemsView.Cast<CollectionsViewModel.SampleItem>()));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task AVisibleSampleTitleUpdatesWhenTheLanguageChanges()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var culture = QBTemplate.Resources.Culture?.Name ?? "en-US";
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            using var vm = new ButtonsViewModel();
            var view = new Buttons(vm);
            var title = view.GetLogicalDescendants().OfType<TextBlock>().First();
            var window = new Window { Content = view };
            window.Show();

            try
            {
                SettingService.ApplyLanguage("en-US");
                Assert.Equal("Buttons", title.Text);
                SettingService.ApplyLanguage("ja-JP");
                Assert.Equal("ボタン", title.Text);
            }
            finally
            {
                SettingService.ApplyLanguage(culture);
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task AboutShowsApplicationInformationAndPlaceholderLicense()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            using var vm = new AboutViewModel();
            var view = new About { DataContext = vm };
            view.Show();
            try
            {
                Assert.Equal("QBTemplate", vm.ApplicationName);
                Assert.StartsWith("Version ", vm.Version);
                Assert.Equal("This is placeholder license text. Replace it with the appropriate license information for your application.", vm.License.Trim());
                Assert.Empty(view.GetLogicalDescendants().OfType<Button>());
            }
            finally
            {
                view.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task SettingPageBindsTheSavedStartupPageAndWritesTheNewSelection()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.toml");
            var store = new TomlSettingStore<AppSettings>(path);
            var settings = new SettingService(store, null!);
            using var vm = new SettingViewModel(settings);
            var view = new SettingPage(vm);
            var window = new Window { Content = view };

            try
            {
                store.Save(new AppSettings { StartUpPage = Pages.Selection });
                settings.Load();
                window.Show();
                var combo = view.GetLogicalDescendants().OfType<ComboBox>().First();
                Assert.Equal(Pages.Selection, combo.SelectedValue);
                combo.SelectedValue = Pages.Buttons;
                settings.Save();
                Assert.Equal(Pages.Buttons, store.Load().Settings.StartUpPage);
            }
            finally
            {
                window.Close();
                File.Delete(path);
            }
        }, CancellationToken.None);
    }
}
