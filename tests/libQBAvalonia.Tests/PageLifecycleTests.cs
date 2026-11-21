using System.Runtime.CompilerServices;
using Avalonia.Controls;
using libQBAvalonia.Attributes;
using Microsoft.Extensions.DependencyInjection;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.ViewModels;
using QBTemplate.Services;
using Xunit;

namespace libQBAvalonia.Tests;

// ページのキャッシュ・破棄(M-1)の回帰テスト。
// 実アプリと同じく、ページごとのDIスコープで生成・破棄されることを、ルートプロバイダー越しに検証する
public class PageLifecycleTests
{
    #region Test Doubles

    // ページ切り替えで破棄されてはならない共有サービス
    private sealed class SharedService : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    // 生成・破棄・ナビゲーション通知を記録する
    private sealed class Tracker
    {
        public List<string> Log { get; } = [];

        public bool ThrowCachedTo { get; set; }

        public int Created(string name) => Log.Count(l => l == $"ctor:{name}");

        public int Disposed(string name) => Log.Count(l => l == $"dispose:{name}");

        public int Alive(string name) => Created(name) - Disposed(name);
    }

    private abstract class TrackedViewModel : INavigationAware, IDisposable
    {
        private readonly Tracker _tracker;

        protected Tracker Tracker => _tracker;

        protected TrackedViewModel(Tracker tracker, SharedService shared)
        {
            _tracker = tracker;
            Shared = shared;
            _tracker.Log.Add($"ctor:{GetType().Name}");
        }

        public SharedService Shared { get; }

        public virtual void OnNavigatedTo(object parameter) => _tracker.Log.Add($"to:{GetType().Name}");

        public void OnNavigatedFrom() => _tracker.Log.Add($"from:{GetType().Name}");

        public void Dispose() => _tracker.Log.Add($"dispose:{GetType().Name}");
    }

    private sealed class CachedViewModel(Tracker t, SharedService s) : TrackedViewModel(t, s);

    private sealed class TransientViewModel(Tracker t, SharedService s) : TrackedViewModel(t, s);

    private sealed class OtherTransientViewModel(Tracker t, SharedService s) : TrackedViewModel(t, s);

    // OnNavigatedToで例外を投げる
    private sealed class ThrowOnToViewModel(Tracker t, SharedService s) : TrackedViewModel(t, s)
    {
        public override void OnNavigatedTo(object parameter)
        {
            base.OnNavigatedTo(parameter);
            throw new InvalidOperationException("to failed");
        }
    }

    // キャッシュ有効で、Trackerの指示があるときだけOnNavigatedToで例外を投げる
    private sealed class ThrowOnToCachedViewModel(Tracker t, SharedService s) : TrackedViewModel(t, s)
    {
        public override void OnNavigatedTo(object parameter)
        {
            base.OnNavigatedTo(parameter);
            if (Tracker.ThrowCachedTo)
            {
                throw new InvalidOperationException("cached to failed");
            }
        }
    }

    private sealed class ThrowOnToCachedView : UserControl
    {
        public ThrowOnToCachedView(ThrowOnToCachedViewModel vm) => DataContext = vm;
    }

    private sealed class ThrowOnToView : UserControl
    {
        public ThrowOnToView(ThrowOnToViewModel vm) => DataContext = vm;
    }

    private sealed class BrokenViewModel : TrackedViewModel
    {
        public BrokenViewModel(Tracker t, SharedService s) : base(t, s)
        {
            throw new InvalidOperationException("broken");
        }
    }

    private sealed class CachedView : UserControl
    {
        public CachedView(CachedViewModel vm) => DataContext = vm;
    }

    private sealed class TransientView : UserControl
    {
        public TransientView(TransientViewModel vm) => DataContext = vm;
    }

    private sealed class OtherTransientView : UserControl
    {
        public OtherTransientView(OtherTransientViewModel vm) => DataContext = vm;
    }

    private sealed class BrokenView : UserControl
    {
        public BrokenView(BrokenViewModel vm) => DataContext = vm;
    }

    private static readonly string Cached = typeof(CachedViewModel).FullName!;
    private static readonly string Transient = typeof(TransientViewModel).FullName!;
    private static readonly string OtherTransient = typeof(OtherTransientViewModel).FullName!;
    private static readonly string ThrowOnTo = typeof(ThrowOnToViewModel).FullName!;
    private static readonly string ThrowOnToCached = typeof(ThrowOnToCachedViewModel).FullName!;
    private static readonly string Broken = typeof(BrokenViewModel).FullName!;

    private sealed class Fixture : IDisposable
    {
        public ServiceProvider Root { get; }

        public Tracker Tracker { get; } = new();

        public SharedService Shared { get; } = new();

        public IPageService Pages { get; }

        public INavigationService Navigation { get; }

        // 実アプリのShellWindowと同じ2つの表示領域
        public Panel EnabledHost { get; } = new();

        public ContentControl DisabledHost { get; } = new();

        // 現在見えているページ
        public Control? Shown => DisabledHost.Content as Control ?? EnabledHost.Children.FirstOrDefault(c => c.IsVisible);

        public Fixture()
        {
            var services = new ServiceCollection();
            services.AddSingleton(Tracker);
            services.AddSingleton(Shared);

            // 実アプリのApp.ConfigureServicesと同じ形で登録する
            services.AddTransient<CachedViewModel>();
            services.AddTransient<CachedView>();
            services.AddSingleton(new PageRegistration(typeof(CachedViewModel), typeof(CachedView), PageCacheMode.Enabled));
            services.AddTransient<TransientViewModel>();
            services.AddTransient<TransientView>();
            services.AddSingleton(new PageRegistration(typeof(TransientViewModel), typeof(TransientView), PageCacheMode.Disabled));
            services.AddTransient<OtherTransientViewModel>();
            services.AddTransient<OtherTransientView>();
            services.AddSingleton(new PageRegistration(typeof(OtherTransientViewModel), typeof(OtherTransientView), PageCacheMode.Disabled));
            services.AddTransient<ThrowOnToViewModel>();
            services.AddTransient<ThrowOnToView>();
            services.AddSingleton(new PageRegistration(typeof(ThrowOnToViewModel), typeof(ThrowOnToView), PageCacheMode.Disabled));
            services.AddTransient<ThrowOnToCachedViewModel>();
            services.AddTransient<ThrowOnToCachedView>();
            services.AddSingleton(new PageRegistration(typeof(ThrowOnToCachedViewModel), typeof(ThrowOnToCachedView), PageCacheMode.Enabled));
            services.AddTransient<BrokenViewModel>();
            services.AddTransient<BrokenView>();
            services.AddSingleton(new PageRegistration(typeof(BrokenViewModel), typeof(BrokenView), PageCacheMode.Disabled));

            services.AddSingleton<IPageService, PageService>();
            services.AddSingleton<INavigationService, NavigationService>();

            Root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            Pages = Root.GetRequiredService<IPageService>();
            Navigation = Root.GetRequiredService<INavigationService>();
            Navigation.Initialize(EnabledHost, DisabledHost);
        }

        public void Dispose() => Root.Dispose();
    }

    #endregion

    // 1. Enabledページは初回だけ生成される
    [Fact]
    public void CachedPageIsCreatedOnlyOnce()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(Cached);

        Assert.Equal(1, f.Tracker.Created(nameof(CachedViewModel)));
    }

    // 2. Enabledページは再表示時に同じインスタンスが返る
    [Fact]
    public void CachedPageReturnsTheSameInstance()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        var first = f.Shown;
        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(Cached);

        Assert.Same(first, f.Shown);
        Assert.Same(first, f.Pages.GetPage(Cached));
    }

    // 3. Enabledページは切り替え時にDisposeされない
    [Fact]
    public void CachedPageIsNotDisposedOnSwitch()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(OtherTransient);

        Assert.Equal(0, f.Tracker.Disposed(nameof(CachedViewModel)));
    }

    // 4. Enabledページは所有者の終了時にDisposeされる
    [Fact]
    public void CachedPageIsDisposedWhenOwnerIsDisposed()
    {
        var f = new Fixture();
        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);

        f.Dispose();

        Assert.Equal(1, f.Tracker.Disposed(nameof(CachedViewModel)));
        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
    }

    // 5. Disabledページは再表示時に新しいインスタンスが生成される
    [Fact]
    public void TransientPageIsRecreatedOnRevisit()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Transient);
        var first = f.Shown;
        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);

        Assert.NotSame(first, f.Shown);
        Assert.Equal(2, f.Tracker.Created(nameof(TransientViewModel)));
    }

    // 6. Disabledページは離脱後に破棄される
    [Fact]
    public void TransientPageIsDisposedWhenLeft()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Transient);
        Assert.Equal(0, f.Tracker.Disposed(nameof(TransientViewModel)));

        f.Navigation.NavigateTo(Cached);

        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
    }

    // 7. 繰り返し切り替えても不要なインスタンスが蓄積しない。
    //    ルートプロバイダーに保持されていないことを、GCで回収されることで確認する
    [Fact]
    public void RepeatedSwitchingDoesNotAccumulateInstances()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached);

        var weak = new List<WeakReference>();
        for (var i = 0; i < 20; i++)
        {
            weak.Add(NavigateAndTrack(f, Transient));
            weak.Add(NavigateAndTrack(f, OtherTransient));
            f.Navigation.NavigateTo(Cached);
        }

        Assert.Equal(0, f.Tracker.Alive(nameof(TransientViewModel)));
        Assert.Equal(0, f.Tracker.Alive(nameof(OtherTransientViewModel)));
        Assert.Equal(1, f.Tracker.Alive(nameof(CachedViewModel)));

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(weak, w => Assert.False(w.IsAlive, "離脱したページがGCで回収されていない(DIコンテナ等に保持されている)"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference NavigateAndTrack(Fixture f, string key)
    {
        f.Navigation.NavigateTo(key);
        return new WeakReference(((Control)f.Shown!).DataContext);
    }

    // 8. 同一ページを再選択しても不要な生成が起きない
    [Fact]
    public void ReselectingTheSamePageDoesNotCreateAgain()
    {
        using var f = new Fixture();

        Assert.True(f.Navigation.NavigateTo(Transient));
        var first = f.Shown;

        Assert.False(f.Navigation.NavigateTo(Transient));

        Assert.Same(first, f.Shown);
        Assert.Equal(1, f.Tracker.Created(nameof(TransientViewModel)));
        Assert.Equal(0, f.Tracker.Disposed(nameof(TransientViewModel)));
    }

    // 9. ナビゲーション失敗時に表示状態と所有権が維持される
    [Fact]
    public void FailedNavigationKeepsDisplayedPageAndOwnership()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Transient);
        var shown = f.Shown;

        Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(Broken));
        Assert.Throws<ArgumentException>(() => f.Navigation.NavigateTo("unknown"));

        Assert.Same(shown, f.Shown);
        Assert.Equal(0, f.Tracker.Disposed(nameof(TransientViewModel)));

        // 失敗後も通常どおり切り替えられ、元のページは離脱時に破棄される
        f.Navigation.NavigateTo(Cached);
        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
    }

    // 10. 共有Singletonサービスがページ切り替えで破棄されない
    [Fact]
    public void SharedSingletonIsNotDisposedBySwitching()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(OtherTransient);
        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);

        Assert.False(f.Shared.Disposed);
        Assert.Same(f.Shared, ((TrackedViewModel)((Control)f.Shown!).DataContext!).Shared);
    }

    // 11. OnNavigatedTo / OnNavigatedFromの呼び出しが仕様どおりである
    [Fact]
    public void NavigationNotificationsFollowTheSpecification()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);
        f.Navigation.NavigateTo(Cached);

        // Cachedは再表示時にもOnNavigatedToが呼ばれ、離脱時はOnNavigatedFromのみで破棄されない
        var cachedEvents = f.Tracker.Log.Where(l => l.EndsWith(nameof(CachedViewModel))).ToList();
        Assert.Equal(
            ["ctor:" + nameof(CachedViewModel), "to:" + nameof(CachedViewModel), "from:" + nameof(CachedViewModel), "to:" + nameof(CachedViewModel)],
            cachedEvents);

        // Transientは離脱時にOnNavigatedFromの後でDisposeされる
        var transientEvents = f.Tracker.Log.Where(l => l.EndsWith(nameof(TransientViewModel))).ToList();
        Assert.Equal(
            ["ctor:" + nameof(TransientViewModel), "to:" + nameof(TransientViewModel), "from:" + nameof(TransientViewModel), "dispose:" + nameof(TransientViewModel)],
            transientEvents);
    }

    private static void AssertDisplayed<TViewModel>(Fixture f, Control expected)
    {
        Assert.Same(expected, f.Shown);
        Assert.IsType<TViewModel>(((Control)f.Shown!).DataContext);
    }

    // OnNavigatedToが例外を投げたら、ナビゲーション失敗として旧ページへ戻る。
    // 旧Transientページは破棄されず、失敗した新Transientページは解放され、Navigatedは通知されない
    [Fact]
    public void OnNavigatedToFailureRollsBackToThePreviousPage()
    {
        using var f = new Fixture();
        var notified = new List<string?>();
        f.Navigation.NavigateTo(Transient);
        var previous = (Control)f.Shown!;
        f.Navigation.Navigated += (_, key) => notified.Add(key);

        var ex = Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(ThrowOnTo));

        Assert.Equal("to failed", ex.Message);
        AssertDisplayed<TransientViewModel>(f, previous);
        Assert.Equal(0, f.Tracker.Disposed(nameof(TransientViewModel)));
        Assert.Equal(1, f.Tracker.Created(nameof(ThrowOnToViewModel)));
        Assert.Equal(1, f.Tracker.Disposed(nameof(ThrowOnToViewModel)));
        Assert.Empty(notified);

        // 離脱を通知済みの旧ページへは、復帰が通知される
        var events = f.Tracker.Log.Where(l => l.EndsWith(nameof(TransientViewModel))).ToList();
        Assert.Equal(
            ["ctor:" + nameof(TransientViewModel), "to:" + nameof(TransientViewModel), "from:" + nameof(TransientViewModel), "to:" + nameof(TransientViewModel)],
            events);

        // 復旧後も通常どおり切り替えられ、旧ページは離脱時に破棄される
        Assert.True(f.Navigation.NavigateTo(OtherTransient));
        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
        Assert.Single(notified);
    }

    // 失敗したナビゲーションのパラメータは記録されない
    [Fact]
    public void OnNavigatedToFailureKeepsTheLastParameter()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached, "p1");

        Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(ThrowOnTo, "p2"));

        // 旧ページ・旧パラメータのまま: 同じ指定は再選択として無視され、別パラメータは通常どおり遷移する
        Assert.False(f.Navigation.NavigateTo(Cached, "p1"));
        Assert.True(f.Navigation.NavigateTo(Cached, "p2"));
    }

    // キャッシュ有効のページで失敗しても所有権は維持される(旧キャッシュページも新キャッシュページも破棄されない)
    [Fact]
    public void OnNavigatedToFailureKeepsCachedOwnership()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached);
        var cached = (Control)f.Shown!;

        // 旧ページがキャッシュ有効、新ページがTransient
        Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(ThrowOnTo));
        AssertDisplayed<CachedViewModel>(f, cached);
        Assert.Equal(0, f.Tracker.Disposed(nameof(CachedViewModel)));

        // 新ページがキャッシュ有効: 失敗しても生成済みインスタンスはキャッシュに残り、次回成功時に再利用される
        f.Tracker.ThrowCachedTo = true;
        Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(ThrowOnToCached));
        AssertDisplayed<CachedViewModel>(f, cached);
        Assert.Equal(0, f.Tracker.Disposed(nameof(ThrowOnToCachedViewModel)));

        f.Tracker.ThrowCachedTo = false;
        Assert.True(f.Navigation.NavigateTo(ThrowOnToCached));
        Assert.Equal(1, f.Tracker.Created(nameof(ThrowOnToCachedViewModel)));
        Assert.Equal(0, f.Tracker.Disposed(nameof(CachedViewModel)));

        // 所有者の終了時にはすべて破棄される
        f.Dispose();
        Assert.Equal(1, f.Tracker.Disposed(nameof(CachedViewModel)));
        Assert.Equal(1, f.Tracker.Disposed(nameof(ThrowOnToCachedViewModel)));
    }

    // 失敗と成功を繰り返しても、Transientインスタンスが蓄積しない
    [Fact]
    public void RepeatedFailuresDoNotAccumulateInstances()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Transient);

        for (var i = 0; i < 10; i++)
        {
            Assert.Throws<InvalidOperationException>(() => f.Navigation.NavigateTo(ThrowOnTo));
            f.Navigation.NavigateTo(OtherTransient);
            f.Navigation.NavigateTo(Transient);
        }

        Assert.Equal(0, f.Tracker.Alive(nameof(ThrowOnToViewModel)));
        Assert.Equal(1, f.Tracker.Alive(nameof(TransientViewModel)));
        Assert.Equal(0, f.Tracker.Alive(nameof(OtherTransientViewModel)));
    }

    // 正常な切り替えの通知順序: 新ページ生成 → 旧ページOnNavigatedFrom → 新ページOnNavigatedTo → 旧ページ破棄 → Navigated
    [Fact]
    public void SuccessfulNavigationFollowsTheSpecifiedOrder()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Transient);
        f.Navigation.Navigated += (_, _) => f.Tracker.Log.Add("navigated");
        f.Tracker.Log.Clear();

        f.Navigation.NavigateTo(OtherTransient);

        Assert.Equal(
            [
                "ctor:" + nameof(OtherTransientViewModel),
                "from:" + nameof(TransientViewModel),
                "to:" + nameof(OtherTransientViewModel),
                "dispose:" + nameof(TransientViewModel),
                "navigated",
            ],
            f.Tracker.Log);
    }

    #region 2リージョン構成

    // Enabled → Enabled: 両ページを保持し、表示だけ切り替える(領域へ追加したまま取り外さない)
    [Fact]
    public void EnabledToEnabledKeepsBothPagesAndOnlyTogglesVisibility()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        var first = f.Shown!;
        f.Navigation.NavigateTo(ThrowOnToCached);
        var second = f.Shown!;

        Assert.NotSame(first, second);
        Assert.Equal([first, second], f.EnabledHost.Children);
        Assert.False(first.IsVisible);
        Assert.True(second.IsVisible);

        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(ThrowOnToCached);

        // 再表示でも同じインスタンスが再利用され、領域への再追加もない
        Assert.Equal([first, second], f.EnabledHost.Children);
        Assert.Same(second, f.Shown);
        Assert.Equal(1, f.Tracker.Created(nameof(CachedViewModel)));
        Assert.Equal(1, f.Tracker.Created(nameof(ThrowOnToCachedViewModel)));
        Assert.Equal(0, f.Tracker.Disposed(nameof(CachedViewModel)));
    }

    // Enabled → Disabled → Enabled: Enabledは非表示で保持され、Disabledは生成・破棄される
    [Fact]
    public void EnabledToDisabledAndBackHidesAndShowsWithoutDetaching()
    {
        using var f = new Fixture();

        f.Navigation.NavigateTo(Cached);
        var cached = f.Shown!;

        f.Navigation.NavigateTo(Transient);
        var transient = f.Shown!;
        Assert.Same(transient, f.DisabledHost.Content);
        Assert.Contains(cached, f.EnabledHost.Children);
        Assert.False(cached.IsVisible);

        f.Navigation.NavigateTo(Cached);
        Assert.Same(cached, f.Shown);
        Assert.Null(f.DisabledHost.Content);
        Assert.Single(f.EnabledHost.Children);
        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
        Assert.Equal(0, f.Tracker.Disposed(nameof(CachedViewModel)));
    }

    // Disabled → Disabled: 旧ページを破棄して新ページを表示する。Disabledの表示中もEnabledは領域に残る
    [Fact]
    public void DisabledToDisabledReplacesAndDisposesThePreviousPage()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached);
        f.Navigation.NavigateTo(Transient);

        f.Navigation.NavigateTo(OtherTransient);

        Assert.IsType<OtherTransientViewModel>(f.Shown!.DataContext);
        Assert.Equal(1, f.Tracker.Disposed(nameof(TransientViewModel)));
        Assert.Single(f.EnabledHost.Children);
    }

    // Enabled → 同じEnabled: 再生成も通知もしない
    [Fact]
    public void ReselectingTheSameEnabledPageDoesNothing()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached);
        var shown = f.Shown;
        f.Tracker.Log.Clear();

        Assert.False(f.Navigation.NavigateTo(Cached));

        Assert.Same(shown, f.Shown);
        Assert.Empty(f.Tracker.Log);
    }

    // 非表示のEnabledページは、入力・フォーカスの対象にならない(レイアウトとヒットテストから外れる)
    [Fact]
    public void HiddenEnabledPagesAreNotVisible()
    {
        using var f = new Fixture();
        f.Navigation.NavigateTo(Cached);
        var cached = f.Shown!;

        f.Navigation.NavigateTo(Transient);

        Assert.False(cached.IsVisible);
        Assert.False(cached.IsEffectivelyVisible);
    }

    #endregion
}
