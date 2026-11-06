using Avalonia.Controls;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.ViewModels;

namespace QBTemplate.Services
{
    // Avaloniaにはフレーム相当がないため、ContentControlへページを差し替え、戻る履歴を自前で保持する
    public class NavigationService
        : INavigationService
    {
        private readonly IPageService _pageService;
        private readonly Stack<Control> _backStack = new();
        private ContentControl _host;
        private object _lastParameterUsed;

        public event EventHandler<string> Navigated;

        public bool CanGoBack => _backStack.Count > 0;

        public NavigationService(IPageService pageService)
        {
            _pageService = pageService;
        }

        public void Initialize(ContentControl host)
        {
            _host ??= host;
        }

        public void UnsubscribeNavigation()
        {
            _host = null;
            _backStack.Clear();
        }

        public void GoBack()
        {
            if (!CanGoBack)
            {
                return;
            }

            if ((_host.Content as Control)?.DataContext is INavigationAware leaving)
            {
                leaving.OnNavigatedFrom();
            }

            var previous = _backStack.Pop();
            _host.Content = previous;
            RaiseNavigated(previous, null);
        }

        public bool NavigateTo(string pageKey, object parameter = null, bool clearNavigation = false)
        {
            var pageType = _pageService.GetPageType(pageKey);

            if (_host.Content?.GetType() == pageType && (parameter == null || parameter.Equals(_lastParameterUsed)))
            {
                return false;
            }

            if (_host.Content is Control current)
            {
                if (current.DataContext is INavigationAware leaving)
                {
                    leaving.OnNavigatedFrom();
                }

                _backStack.Push(current);
            }

            var page = _pageService.GetPage(pageKey);
            _host.Content = page;
            _lastParameterUsed = parameter;

            if (clearNavigation)
            {
                CleanNavigation();
            }

            RaiseNavigated(page, parameter);
            return true;
        }

        public void CleanNavigation()
        {
            _backStack.Clear();
        }

        private void RaiseNavigated(Control page, object parameter)
        {
            if (page.DataContext is INavigationAware navigationAware)
            {
                navigationAware.OnNavigatedTo(parameter);
            }

            Navigated?.Invoke(this, page.DataContext?.GetType().FullName);
        }
    }
}
