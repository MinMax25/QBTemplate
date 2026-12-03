using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using libQBAvalonia.Behaviors;
using libQBAvalonia.Controls;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBTemplate.Tests.Support;
using QBTemplate.Models;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using Xunit;

namespace QBTemplate.Tests;

public class SamplePageTests
{
    // FIND-09 対応: Avalonia.Controls.DataGrid は OS 判定ではなく PlatformSettings.HotkeyConfiguration.CommandModifiers を参照する。
    // Avalonia.Headless の既定は macOS を含め KeyModifiers.Control であるため、実行中の PlatformSettings から取得して整合させる。
    // 実機 macOS GUI（Avalonia.Native）での Cmd（Meta）操作は G5 実機 GUI スモークで別途確認する。
    private static KeyModifiers GetMultiSelectModifier() =>
        Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers
        ?? KeyModifiers.Control;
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
                    var icon = Assert.Single(page.GetLogicalDescendants().OfType<PathIcon>(),
                        icon => icon.Classes.Contains("PageIcon"));
                    var geometry = Assert.IsType<StreamGeometry>(icon.Data);
                    Assert.True(geometry.Bounds.Width > 0 && geometry.Bounds.Height > 0);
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
                Assert.Equal(1, extendBehavior.SelectedCount);
                Assert.Equal("Rows: 12", statusTexts[0].Text);
                Assert.Equal("Selected: 1", statusTexts[1].Text);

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
    public async Task CollectionsGroupExpansionSyncsSelectionCountsAndDeleteCommand()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var culture = QBTemplate.Resources.Culture?.Name ?? "en-US";
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            SettingService.ApplyLanguage("en-US");
            using var collections = new CollectionsViewModel();
            var view = new Collections(collections);
            var window = new Window { Content = view, Width = 1000, Height = 900 };
            using var bindingCapture = BindingLogCaptureSink.BeginCapture();
            window.Show();
            window.Activate();

            try
            {
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var grid = view.GetLogicalDescendants().OfType<DataGrid>().Single();
                var statusBar = view.GetLogicalDescendants().OfType<DataGridStatusBar>().Single();
                var extendBehavior = Interaction.GetBehaviors(grid).OfType<DataGridExtendBehavior>().Single();
                var statusTexts = statusBar.GetVisualDescendants().OfType<TextBlock>().ToList();

                grid.SelectedItems.Clear();
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, isPrimary: true);
                ulong timestamp = 1;

                void SetGroupExpanded(string groupName, bool isExpanded)
                {
                    var group = Assert.Single(
                        collections.ItemsView.Groups.OfType<DataGridCollectionViewGroup>(),
                        g => Equals(g.Key, groupName));
                    if (isExpanded)
                    {
                        grid.ExpandRowGroup(group, true);
                    }
                    else
                    {
                        grid.CollapseRowGroup(group, true);
                    }
                    Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                }

                void ClickRow(CollectionsViewModel.SampleItem item, KeyModifiers modifiers = KeyModifiers.None)
                {
                    var row = Assert.Single(grid.GetVisualDescendants().OfType<DataGridRow>(), r => ReferenceEquals(r.DataContext, item));
                    var idCell = row.GetVisualDescendants().OfType<DataGridCell>().First(c => c.Bounds.Width >= 50);
                    var target = (InputElement?)idCell.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault() ?? idCell;
                    var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;

                    var pressedProps = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                    target.RaiseEvent(new PointerPressedEventArgs(target, pointer, window, point, timestamp++, pressedProps, modifiers));
                    var releasedProps = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
                    target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, window, point, timestamp++, releasedProps, modifiers, MouseButton.Left));
                    window.UpdateLayout();
                }

                Avalonia.Controls.Primitives.ToggleButton GetExpander(string groupName)
                {
                    var header = Assert.Single(
                        grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>(),
                        h => h.DataContext is DataGridCollectionViewGroup g && Equals(g.Key, groupName));
                    return Assert.Single(header.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>(), b => b.Name == "PART_ExpanderButton");
                }

                void AssertSelection(int expectedRows, params CollectionsViewModel.SampleItem[] expected)
                {
                    var expectedSorted = expected.OrderBy(x => x.Id).ToArray();
                    var actualGrid = grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().OrderBy(x => x.Id).ToArray();
                    var actualVm = collections.SelectedItems.OrderBy(x => x.Id).ToArray();

                    Assert.Equal(expectedSorted, actualGrid);
                    Assert.Equal(expectedSorted, actualVm);
                    Assert.Same(expected.Length == 1 ? expected[0] : null, collections.SelectedItem);
                    Assert.Equal(expected.Length, extendBehavior.SelectedCount);
                    Assert.Equal(expectedRows, extendBehavior.VisibleCount);
                    Assert.Equal($"Rows: {expectedRows}", statusTexts[0].Text);
                    Assert.Equal($"Selected: {expected.Length}", statusTexts[1].Text);
                    Assert.Equal(expected.Length > 0, collections.DeleteCommand.CanExecute(null));
                }

                void AssertSelectionMatchesGrid(int expectedRows)
                {
                    var actualGrid = grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().OrderBy(x => x.Id).ToArray();
                    AssertSelection(expectedRows, actualGrid);
                }

                var items = collections.Items.ToArray();
                var multiSelectModifier = GetMultiSelectModifier();

                // 1. 複数グループにまたがる複数選択 (Group A: Item 1, Group B: Item 5)
                ClickRow(items[0]);
                ClickRow(items[4], multiSelectModifier);
                AssertSelection(12, items[0], items[4]);

                // 2. グループ折りたたみ・再展開後の実際の選択状態と ViewModel・件数・DeleteCommand が同期すること
                SetGroupExpanded("Group C", false);
                Assert.Equal(false, GetExpander("Group C").IsChecked);
                AssertSelectionMatchesGrid(12);

                SetGroupExpanded("Group C", true);
                Assert.Equal(true, GetExpander("Group C").IsChecked);
                AssertSelectionMatchesGrid(12);

                // 3. ShrinkAll / ExpandAll が全グループに機能し、選択状態・件数・DeleteCommand が一致すること
                collections.ShrinkAllCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(false, GetExpander("Group A").IsChecked);
                Assert.Equal(false, GetExpander("Group B").IsChecked);
                Assert.Equal(false, GetExpander("Group C").IsChecked);
                AssertSelectionMatchesGrid(12);

                collections.ExpandAllCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(true, GetExpander("Group A").IsChecked);
                Assert.Equal(true, GetExpander("Group B").IsChecked);
                Assert.Equal(true, GetExpander("Group C").IsChecked);
                AssertSelectionMatchesGrid(12);

                // 4. グループ再展開後も通常の複数選択・個別解除・削除が正常に機能すること
                ClickRow(items[0]);
                ClickRow(items[4], multiSelectModifier);
                AssertSelection(12, items[0], items[4]);

                ClickRow(items[0], multiSelectModifier);
                AssertSelection(12, items[4]);

                ClickRow(items[0], multiSelectModifier);
                AssertSelection(12, items[0], items[4]);

                collections.DeleteCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(10, collections.Items.Count);
                Assert.DoesNotContain(items[0], collections.Items);
                Assert.DoesNotContain(items[4], collections.Items);
                AssertSelectionMatchesGrid(10);

                Assert.Empty(bindingCapture.Errors);
            }
            finally
            {
                SettingService.ApplyLanguage(culture);
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Fact]
    public async Task CollectionsMultiSelectionDeleteAndFilterFollowUserInput()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            var culture = QBTemplate.Resources.Culture?.Name ?? "en-US";
            LocalizationManager.Instance.RegisterResourceManager("QBTemplate.Resources", QBTemplate.Resources.ResourceManager);
            SettingService.ApplyLanguage("en-US");
            using var collections = new CollectionsViewModel();
            var view = new Collections(collections);
            var window = new Window { Content = view, Width = 1000, Height = 900 };
            using var bindingCapture = BindingLogCaptureSink.BeginCapture();
            window.Show();
            window.Activate();

            try
            {
                window.UpdateLayout();

                var filterBox = view.GetLogicalDescendants().OfType<TextBox>().Single();
                var grid = view.GetLogicalDescendants().OfType<DataGrid>().Single();
                var statusBar = view.GetLogicalDescendants().OfType<DataGridStatusBar>().Single();
                var extendBehavior = Interaction.GetBehaviors(grid).OfType<DataGridExtendBehavior>().Single();
                var statusTexts = statusBar.GetVisualDescendants().OfType<TextBlock>().ToList();

                Assert.Equal(DataGridSelectionMode.Extended, grid.SelectionMode);

                grid.SelectedItems.Clear();
                window.UpdateLayout();

                var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, isPrimary: true);
                ulong timestamp = 1;

                void ClickRow(CollectionsViewModel.SampleItem item, KeyModifiers modifiers = KeyModifiers.None)
                {
                    var row = Assert.Single(grid.GetVisualDescendants().OfType<DataGridRow>(), r => ReferenceEquals(r.DataContext, item));
                    var idCell = row.GetVisualDescendants().OfType<DataGridCell>().First(c => c.Bounds.Width >= 50);
                    var target = (InputElement?)idCell.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault() ?? idCell;
                    var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;

                    var pressedProps = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                    target.RaiseEvent(new PointerPressedEventArgs(target, pointer, window, point, timestamp++, pressedProps, modifiers));
                    var releasedProps = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
                    target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, window, point, timestamp++, releasedProps, modifiers, MouseButton.Left));
                    window.UpdateLayout();
                }

                void AssertSelection(params CollectionsViewModel.SampleItem[] expected)
                {
                    var actualGrid = grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().OrderBy(x => x.Id).ToArray();
                    var actualVm = collections.SelectedItems.OrderBy(x => x.Id).ToArray();
                    var expectedSorted = expected.OrderBy(x => x.Id).ToArray();

                    Assert.Equal(expectedSorted, actualGrid);
                    Assert.Equal(expectedSorted, actualVm);
                    Assert.Same(expected.Length == 1 ? expected[0] : null, collections.SelectedItem);
                    Assert.Equal(expected.Length, extendBehavior.SelectedCount);
                    Assert.Equal($"Selected: {expected.Length}", statusTexts[1].Text);
                    Assert.Equal(expected.Length > 0, collections.DeleteCommand.CanExecute(null));
                }

                var items = collections.Items.ToArray();
                var multiSelectModifier = GetMultiSelectModifier();

                // 1. 単一クリックで1件選択
                ClickRow(items[0]);
                AssertSelection(items[0]);

                // 2. コマンド修飾キー+クリックで別行（別グループ含む）を追加選択
                ClickRow(items[4], multiSelectModifier);
                AssertSelection(items[0], items[4]);

                // 3. コマンド修飾キー+クリックで1件解除して残り1件へ戻る
                ClickRow(items[0], multiSelectModifier);
                AssertSelection(items[4]);

                // 4. Shift+クリックで範囲選択（Item 5..Item 7 の3件）
                ClickRow(items[6], KeyModifiers.Shift);
                AssertSelection(items[4], items[5], items[6]);

                // 5. 複数選択時の削除で選択した全行が削除されること
                collections.DeleteCommand.Execute(null);
                window.UpdateLayout();
                Assert.Equal(9, collections.Items.Count);
                Assert.DoesNotContain(items[4], collections.Items);
                Assert.DoesNotContain(items[5], collections.Items);
                Assert.DoesNotContain(items[6], collections.Items);
                Assert.Equal(9, extendBehavior.TotalCount);
                Assert.Equal(9, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 9", statusTexts[0].Text);
                AssertSelection(grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().ToArray());

                // 6. フィルター適用・解除時の選択状態と件数表示の追従
                ClickRow(items[0]);
                ClickRow(items[1], multiSelectModifier);
                AssertSelection(items[0], items[1]);

                filterBox.Text = "Item 1";
                window.UpdateLayout();
                Assert.True(extendBehavior.IsFiltered);
                Assert.Equal(9, extendBehavior.TotalCount);
                Assert.Equal(4, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 4 / 9", statusTexts[0].Text);
                AssertSelection(grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().ToArray());

                filterBox.Clear();
                window.UpdateLayout();
                Assert.False(extendBehavior.IsFiltered);
                Assert.Equal(9, extendBehavior.TotalCount);
                Assert.Equal(9, extendBehavior.VisibleCount);
                Assert.Equal("Rows: 9", statusTexts[0].Text);
                AssertSelection(grid.SelectedItems.Cast<CollectionsViewModel.SampleItem>().ToArray());

                Assert.Empty(bindingCapture.Errors);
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
                Assert.EndsWith($" {AboutViewModel.ResolveVersion(typeof(QBTemplate.App).Assembly)}", vm.Version);
                var licensePath = Path.Combine(AppContext.BaseDirectory, "Resources", "license.txt");
                Assert.True(File.Exists(licensePath));
                var expectedLicense = File.ReadAllText(licensePath);
                Assert.Contains("placeholder license text", expectedLicense, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(expectedLicense, vm.License);
                Assert.Contains("Avalonia.Controls.DataGrid 12.1.2", vm.License);
                Assert.DoesNotContain("Material.Icons", vm.License, StringComparison.OrdinalIgnoreCase);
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
