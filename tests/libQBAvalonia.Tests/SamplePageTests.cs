using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using libQBAvalonia.Behaviors;
using libQBAvalonia.Controls;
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
                var textBoxes = inputView.GetLogicalDescendants().OfType<TextBox>().ToList();
                var name = textBoxes[0];
                var notes = textBoxes[1];
                Assert.Contains("qb-clear-text", name.Classes);
                Assert.DoesNotContain("qb-clear-text", notes.Classes);

                Assert.True(input.HasErrors);
                name.Text = "Example";
                Assert.Equal("Example", input.Name);
                Assert.False(input.HasErrors);
                name.Clear();
                Assert.Equal(string.Empty, input.Name);
                Assert.True(input.HasErrors);
                name.Text = "Recovered";
                Assert.False(input.HasErrors);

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
                var colorPicker = selectionView.GetLogicalDescendants().OfType<FlyoutColorPicker>().Single();
                combo.SelectedIndex = 1;
                check.IsChecked = true;
                slider.Value = 42;
                colorPicker.Color = Colors.Tomato;
                Assert.Equal("tab2", selection.SelectedOption);
                Assert.True(selection.IsOptionEnabled);
                Assert.Equal(42, selection.Volume);
                Assert.Equal(Colors.Tomato, selection.SelectedColor);

                selection.SelectedColor = Colors.LimeGreen;
                Assert.Equal(Colors.LimeGreen, colorPicker.Color);

                Assert.True(ComboBoxHelper.GetIsClearEnabled(combo));
                var clearComboButton = combo.GetVisualDescendants().OfType<Button>().First(b => b.IsVisible);
                Assert.True(clearComboButton.Focus());
                clearComboButton.RaiseEvent(new Avalonia.Input.KeyEventArgs
                {
                    RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent,
                    Key = Avalonia.Input.Key.Enter
                });
                Assert.Equal(-1, combo.SelectedIndex);
                Assert.Null(selection.SelectedOption);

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
    public async Task CollectionsStatusBarAndFilterReflectAllRowStates()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var culture = QBTemplate.Resources.Culture?.Name ?? "en-US";
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            SettingService.ApplyLanguage("en-US");
            using var collections = new CollectionsViewModel();
            var view = new Collections(collections);
            var window = new Window { Content = view, Width = 1000, Height = 600 };
            window.Show();
            window.UpdateLayout();

            try
            {
                var filterBox = view.GetLogicalDescendants().OfType<TextBox>().Single();
                var grid = view.GetLogicalDescendants().OfType<DataGrid>().Single();
                var statusBar = view.GetLogicalDescendants().OfType<DataGridStatusBar>().Single();
                var extendBehavior = Interaction.GetBehaviors(grid).OfType<DataGridExtendBehavior>().Single();
                var statusTexts = statusBar.GetVisualDescendants().OfType<TextBlock>().ToList();

                Assert.Contains("qb-clear-text", filterBox.Classes);
                Assert.Null(collections.ItemsView.Filter);
                Assert.False(extendBehavior.IsFiltered);
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);
                Assert.Equal(0, extendBehavior.SelectedCount);
                Assert.Equal("Rows: 12", statusTexts[0].Text);
                Assert.Equal("Selected: 0", statusTexts[1].Text);

                // フィルター適用
                filterBox.Text = "Item 1";
                window.UpdateLayout();
                Assert.NotNull(collections.ItemsView.Filter);
                Assert.True(extendBehavior.IsFiltered);
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(4, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 4 / 12", statusTexts[0].Text);

                // フィルター結果0件
                filterBox.Text = "NoSuchItem";
                window.UpdateLayout();
                Assert.True(extendBehavior.IsFiltered);
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(0, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 0 / 12", statusTexts[0].Text);

                // クリア操作でフィルター解除
                filterBox.Clear();
                window.UpdateLayout();
                Assert.Equal(string.Empty, collections.FilterText);
                Assert.Null(collections.ItemsView.Filter);
                Assert.False(extendBehavior.IsFiltered);
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 12", statusTexts[0].Text);

                // 選択・選択解除
                grid.SelectedItem = collections.Items[0];
                window.UpdateLayout();
                Assert.Equal(1, extendBehavior.SelectedCount);
                Assert.Equal("Selected: 1", statusTexts[1].Text);

                grid.SelectedItem = null;
                window.UpdateLayout();
                Assert.Equal(0, extendBehavior.SelectedCount);
                Assert.Equal("Selected: 0", statusTexts[1].Text);

                // 追加・削除
                collections.AddCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(13, extendBehavior.TotalCount);
                Assert.Equal(13, extendBehavior.VisibleCount);

                grid.SelectedItem = collections.Items[^1];
                window.UpdateLayout();
                collections.DeleteCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);
                Assert.Equal(1, extendBehavior.SelectedCount);

                grid.SelectedItem = null;
                window.UpdateLayout();
                Assert.Equal(0, extendBehavior.SelectedCount);

                // グループ一括折り畳み・展開で件数が変わらないこと
                collections.ShrinkAllCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);

                collections.ExpandAllCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);

                // ソート操作後も件数が変わらないこと
                collections.ItemsView.SortDescriptions.Add(DataGridSortDescription.FromPath(nameof(CollectionsViewModel.SampleItem.Name)));
                window.UpdateLayout();
                Assert.Equal(12, extendBehavior.TotalCount);
                Assert.Equal(12, extendBehavior.VisibleCount);
            }
            finally
            {
                SettingService.ApplyLanguage(culture);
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
