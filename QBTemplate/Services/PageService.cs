using Avalonia.Controls;
using QBTemplate.Contracts.Services;

namespace QBTemplate.Services
{
    public class PageService : IPageService
    {
        private readonly Dictionary<string, Type> _pages = [];
        private readonly IServiceProvider _serviceProvider;

        public PageService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            Configure(App._pages);
        }

        public Type GetPageType(string key)
        {
            Type pageType;
            lock (_pages)
            {
                if (!_pages.TryGetValue(key, out pageType))
                {
                    throw new ArgumentException($"Page not found: {key}. Did you forget to call PageService.Configure?");
                }
            }

            return pageType;
        }

        public Control GetPage(string key)
        {
            var pageType = GetPageType(key);
            return _serviceProvider.GetService(pageType) as Control;
        }

        private void Configure(Dictionary<Type, Type> items)
        {
            foreach (var item in items)
            {
                lock (_pages)
                {
                    _pages.Add(item.Key.FullName, item.Value);
                }
            }
        }
    }
}
