using Avalonia.Controls;
using libQBAvalonia.Attributes;
using Microsoft.Extensions.DependencyInjection;
using QBTemplate.Contracts.Services;

namespace QBTemplate.Services
{
    // ページごとにDIスコープを作り、そのスコープにView/ViewModelの寿命を持たせる。
    // ルートプロバイダーから直接解決すると、破棄可能なTransientがアプリ終了まで保持されるため。
    // スコープを破棄すると、スコープ内で解決したIDisposable(ViewModel)が破棄される。
    // Singletonはルートが所有しており、スコープを破棄しても破棄されない。
    public sealed class PageService : IPageService, IDisposable
    {
        private readonly Dictionary<string, PageRegistration> _pages = [];
        private readonly IServiceScopeFactory _scopeFactory;

        // キャッシュ有効のページ(ページ型ごとに1つ)
        private readonly Dictionary<string, PageEntry> _cache = [];

        // 離脱時に破棄する、キャッシュ無効のページ
        private readonly Dictionary<Control, IServiceScope> _transient = [];

        private readonly object _gate = new();
        private bool _disposed;

        private sealed record PageEntry(Control Page, IServiceScope Scope);

        public PageService(IServiceScopeFactory scopeFactory, IEnumerable<PageRegistration> registrations)
        {
            _scopeFactory = scopeFactory;

            foreach (var item in registrations)
            {
                _pages.Add(item.ViewModelType.FullName, item);
            }
        }

        public Type GetPageType(string key)
        {
            return GetRegistration(key).ViewType;
        }

        public PageCacheMode GetCacheMode(string key)
        {
            return GetRegistration(key).CacheMode;
        }

        public Control GetPage(string key)
        {
            var registration = GetRegistration(key);

            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                if (registration.CacheMode == PageCacheMode.Enabled)
                {
                    if (_cache.TryGetValue(key, out var cached))
                    {
                        return cached.Page;
                    }

                    var created = Create(registration);
                    _cache.Add(key, created);
                    return created.Page;
                }

                var entry = Create(registration);
                _transient.Add(entry.Page, entry.Scope);
                return entry.Page;
            }
        }

        public void Release(Control page)
        {
            if (page == null)
            {
                return;
            }

            IServiceScope scope;
            lock (_gate)
            {
                // キャッシュ有効のページは_transientに存在しないため、何もしない
                if (!_transient.Remove(page, out scope))
                {
                    return;
                }
            }

            scope.Dispose();
        }

        public void Dispose()
        {
            List<IServiceScope> scopes;
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                scopes = [.. _cache.Values.Select(e => e.Scope), .. _transient.Values];
                _cache.Clear();
                _transient.Clear();
            }

            foreach (var scope in scopes)
            {
                scope.Dispose();
            }
        }

        private PageRegistration GetRegistration(string key)
        {
            lock (_gate)
            {
                if (!_pages.TryGetValue(key, out var registration))
                {
                    throw new ArgumentException($"Page not found: {key}. Did you forget to add the DIPage attribute?");
                }

                return registration;
            }
        }

        // スコープを作ってViewを解決する。失敗した場合はスコープを破棄して何も残さない
        private PageEntry Create(PageRegistration registration)
        {
            var scope = _scopeFactory.CreateScope();
            try
            {
                var page = (Control)scope.ServiceProvider.GetRequiredService(registration.ViewType);
                return new PageEntry(page, scope);
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }
    }
}
