using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Services;
using QBTemplate.Services;
using QBTemplate.ViewModels;
using QBTemplate.Views;
using libQBAvalonia.Attributes;
using Xunit;

namespace libQBAvalonia.Tests;

public class Page2RevisitTests
{
    private static Lazy<HeadlessUnitTestSession> Session => HeadlessTestSession.Instance;

    private sealed class StubContainer : IDIContainer
    {
        public INavigationService Navigation => null!;
        public libQBAvalonia.DialogServices.IDialogService Dialog => null!;
        public libQBAvalonia.WindowServices.IWindowService WindowService => null!;
        public ISettingService SettingService => null!;
        public void Initialize() { }
        public void Flush() { }
    }

    private sealed class FakeNavVm : QBTemplate.Contracts.ViewModels.INavigationAware
    {
        public List<string> Log { get; } = [];
        public void OnNavigatedFrom() => Log.Add("from");
        public void OnNavigatedTo(object parameter) => Log.Add("to");
    }

    private sealed class ThrowOnAttachPage : UserControl
    {
        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            throw new InvalidOperationException("attach failed");
        }
    }

    private sealed class FlakyAttachPage : UserControl
    {
        public bool FailOnAttach { get; set; }

        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            if (FailOnAttach)
            {
                throw new InvalidOperationException("restore failed");
            }

            base.OnAttachedToVisualTree(e);
        }
    }

    private sealed class CountingPage : UserControl
    {
        public int Attached { get; private set; }
        public int Detached { get; private set; }

        protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            Attached++;
            base.OnAttachedToVisualTree(e);
        }

        protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
        {
            Detached++;
            base.OnDetachedFromVisualTree(e);
        }
    }

    private sealed class FakePageService : IPageService
    {
        private readonly Dictionary<string, (Control Page, PageCacheMode Mode)> _pages = [];

        public List<Control> Released { get; } = [];

        public void Add(string key, Control page, PageCacheMode mode) => _pages[key] = (page, mode);

        public Type GetPageType(string key) => _pages[key].Page.GetType();
        public PageCacheMode GetCacheMode(string key) => _pages[key].Mode;
        public Control GetPage(string key) => _pages[key].Page;

        public void Release(Control page)
        {
            if (_pages.Values.Any(p => ReferenceEquals(p.Page, page) && p.Mode == PageCacheMode.Disabled))
            {
                Released.Add(page);
            }
        }
    }

    private sealed class Shell
    {
        public Panel EnabledHost { get; } = new();
        public ContentControl DisabledHost { get; } = new();
        public Window Window { get; }

        public Shell()
        {
            Window = new Window { Content = new Grid { Children = { EnabledHost, DisabledHost } }, Width = 1000, Height = 600 };
            Window.Show();
            Window.UpdateLayout();
        }

        public Control? Shown => DisabledHost.Content as Control ?? EnabledHost.Children.FirstOrDefault(c => c.IsVisible);
    }

    [Fact]
    public async Task CachedPage2StaysInTheVisualTreeAcrossSwitches()
    {
        await Session.Value.Dispatch(() =>
        {
            var vm = new Page2ViewModel(new StubContainer());
            var page2 = new Page2(vm);
            var counting = new CountingPage { Content = page2 };
            var other = new TextBlock { Text = "other" };

            var pages = new FakePageService();
            pages.Add("page2", counting, PageCacheMode.Enabled);
            pages.Add("other", other, PageCacheMode.Disabled);

            var shell = new Shell();
            var nav = new NavigationService(pages);
            nav.Initialize(shell.EnabledHost, shell.DisabledHost);

            for (var i = 0; i < 3; i++)
            {
                nav.NavigateTo("page2");
                shell.Window.UpdateLayout();
                nav.NavigateTo("other");
                shell.Window.UpdateLayout();
            }

            nav.NavigateTo("page2");
            shell.Window.UpdateLayout();

            var grid = page2.GetLogicalDescendants().OfType<DataGrid>().First();
            Assert.Same(counting, shell.Shown);
            Assert.Equal(1, counting.Attached);
            Assert.Equal(0, counting.Detached);
            Assert.Same(vm.ItemsView, grid.ItemsSource);
            Assert.DoesNotContain(counting, pages.Released);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task SelectionIsKeptAcrossSwitches()
    {
        await Session.Value.Dispatch(() =>
        {
            var vm = new Page2ViewModel(new StubContainer());
            var pages = new FakePageService();
            pages.Add("page2", new Page2(vm), PageCacheMode.Enabled);
            pages.Add("other", new TextBlock(), PageCacheMode.Disabled);

            var shell = new Shell();
            var nav = new NavigationService(pages);
            nav.Initialize(shell.EnabledHost, shell.DisabledHost);

            nav.NavigateTo("page2");
            shell.Window.UpdateLayout();
            var selected = vm.Items[2];
            vm.SelectedItem = selected;
            shell.Window.UpdateLayout();

            nav.NavigateTo("other");
            shell.Window.UpdateLayout();
            nav.NavigateTo("page2");
            shell.Window.UpdateLayout();

            Assert.Same(selected, vm.SelectedItem);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task EnabledPageIsNotRemovedWhileADisabledPageIsShown()
    {
        await Session.Value.Dispatch(() =>
        {
            var enabled = new CountingPage();
            var pages = new FakePageService();
            pages.Add("e", enabled, PageCacheMode.Enabled);
            pages.Add("d1", new TextBlock(), PageCacheMode.Disabled);
            pages.Add("d2", new TextBlock(), PageCacheMode.Disabled);

            var shell = new Shell();
            var nav = new NavigationService(pages);
            nav.Initialize(shell.EnabledHost, shell.DisabledHost);

            nav.NavigateTo("e");
            nav.NavigateTo("d1");
            nav.NavigateTo("d2");
            shell.Window.UpdateLayout();

            Assert.Contains(enabled, shell.EnabledHost.Children);
            Assert.False(enabled.IsVisible);
            Assert.Equal(1, enabled.Attached);
            Assert.Equal(0, enabled.Detached);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task FailedDisplayRollsBack()
    {
        await Session.Value.Dispatch(() =>
        {
            var currentVm = new FakeNavVm();
            var current = new UserControl { DataContext = currentVm };
            var next = new ThrowOnAttachPage();
            var pages = new FakePageService();
            pages.Add("current", current, PageCacheMode.Disabled);
            pages.Add("next", next, PageCacheMode.Disabled);

            var shell = new Shell();
            var nav = new NavigationService(pages);
            nav.Initialize(shell.EnabledHost, shell.DisabledHost);
            nav.NavigateTo("current");
            shell.Window.UpdateLayout();
            currentVm.Log.Clear();

            Assert.Throws<InvalidOperationException>(() => nav.NavigateTo("next"));

            Assert.Same(current, shell.Shown);
            Assert.Equal([next], pages.Released);
            Assert.Equal(["from", "to"], currentVm.Log);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task FailedRestoreIsReportedAndDoesNotReleaseADisplayedPage()
    {
        await Session.Value.Dispatch(() =>
        {
            var currentVm = new FakeNavVm();
            var current = new FlakyAttachPage { DataContext = currentVm };
            var next = new ThrowOnAttachPage();
            var pages = new FakePageService();
            pages.Add("current", current, PageCacheMode.Disabled);
            pages.Add("next", next, PageCacheMode.Disabled);

            var shell = new Shell();
            var nav = new NavigationService(pages);
            nav.Initialize(shell.EnabledHost, shell.DisabledHost);
            nav.NavigateTo("current");
            shell.Window.UpdateLayout();
            currentVm.Log.Clear();

            current.FailOnAttach = true;
            var ex = Assert.Throws<AggregateException>(() => nav.NavigateTo("next"));

            Assert.Equal("attach failed", ex.InnerExceptions[0].Message);
            Assert.Contains(ex.InnerExceptions, e => e.Message == "restore failed");
            Assert.Contains("rollback was incomplete", ex.Message);

            Assert.DoesNotContain(current, pages.Released);
            Assert.Equal(!ReferenceEquals(shell.DisabledHost.Content, next), pages.Released.Contains(next));
             
            Assert.Equal(["from"], currentVm.Log);
        }, CancellationToken.None);
    }

    [Fact]
    public async Task ShellWindowDefinesBothPageHostsInTheSameArea()
    {
        await Session.Value.Dispatch(() =>
        {
            var window = new ShellWindow();
            window.Show();
            window.UpdateLayout();

            var enabled = window.GetEnabledPageHost();
            var disabled = window.GetDisabledPageHost();

            Assert.NotNull(enabled);
            Assert.NotNull(disabled);
            Assert.Same(enabled.Parent, disabled.Parent);
        }, CancellationToken.None);
    }
}
