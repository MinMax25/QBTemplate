using Avalonia.Controls;
using libQBAvalonia.Attributes;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.ViewModels;

namespace QBTemplate.Services
{
    // Avaloniaにはフレーム相当がないため、アプリ側の2つの表示領域へページを表示する。
    // サイドバーはタブ切り替え型のため、戻る履歴は持たない。
    // - キャッシュ有効(Enabled)のページ:Panelに追加したままVisual Treeに残し、IsVisibleで表示・非表示を切り替える
    // - キャッシュ無効(Disabled)のページ:ContentControlのContentを差し替える
    // ページの生成・キャッシュ・破棄はIPageServiceが担当し、ここは遷移の手順と表示の切り替えだけを担当する。
    public class NavigationService
        : INavigationService
    {
        private readonly IPageService _pageService;
        private Panel _enabledHost;
        private ContentControl _disabledHost;

        // 現在表示中のページ
        private Control _current;
        private PageCacheMode _currentMode;
        private string _currentKey;
        private object _lastParameterUsed;

        public event EventHandler<string> Navigated;

        public NavigationService(IPageService pageService)
        {
            _pageService = pageService;
        }

        public void Initialize(Panel enabledHost, ContentControl disabledHost)
        {
            _enabledHost ??= enabledHost;
            _disabledHost ??= disabledHost;
        }

        public void UnsubscribeNavigation()
        {
            var current = _current;
            if (current != null)
            {
                if (current.DataContext is INavigationAware leaving)
                {
                    leaving.OnNavigatedFrom();
                }

                Display(null, default);
                _current = null;
                _currentKey = null;
                _pageService.Release(current);
            }

            _enabledHost = null;
            _disabledHost = null;
        }

        public bool NavigateTo(string pageKey, object parameter = null)
        {
            // 未登録のキーは、状態を変える前にここで例外になる
            var mode = _pageService.GetCacheMode(pageKey);

            if (_currentKey == pageKey && (parameter == null || parameter.Equals(_lastParameterUsed)))
            {
                return false;
            }

            // 1. 新しいページを先に取得する。失敗した場合は表示中のページに触れない
            var page = _pageService.GetPage(pageKey);
            var current = _current;
            var currentMode = _currentMode;
            var leftCurrent = false;

            try
            {
                // 2. 旧ページへ離脱を通知し、3. 表示を新ページへ切り替える
                if (current?.DataContext is INavigationAware leaving)
                {
                    leaving.OnNavigatedFrom();
                    leftCurrent = true;
                }

                Display(page, mode);

                // 4. 新ページへ到着を通知する。旧ページは、この成功を確認するまで破棄しない
                if (page.DataContext is INavigationAware arriving)
                {
                    arriving.OnNavigatedTo(parameter);
                }
            }
            catch (Exception ex)
            {
                // 失敗はナビゲーション全体の失敗として扱い、旧ページへ戻す(元の例外は呼び出し元へ伝える)
                var rollbackErrors = Rollback(current, currentMode, page, mode, leftCurrent);
                if (rollbackErrors.Count == 0)
                {
                    throw;
                }

                // 復旧に失敗した場合は成功したように扱わず、元の例外と復旧の失敗、残った状態を伝える
                var detail = $"Navigation to '{pageKey}' failed and rollback was incomplete. "
                    + $"Displayed: {DescribeDisplayed()}, "
                    + $"restored previous page: {(current == null ? IsEmpty() : IsDisplayed(current, currentMode))}.";
                System.Diagnostics.Trace.TraceError(detail + Environment.NewLine + ex);
                throw new AggregateException(detail, [ex, .. rollbackErrors]);
            }

            // 5. 成功が確定してから、現在のページとパラメータを記録し、離れたページを手放す
            //    (キャッシュ有効のページは破棄されない)
            _current = page;
            _currentMode = mode;
            _currentKey = pageKey;
            _lastParameterUsed = parameter;

            try
            {
                if (current != null && !ReferenceEquals(current, page))
                {
                    _pageService.Release(current);
                }
            }
            finally
            {
                // 6. 購読者へ通知する(旧ページの解放に失敗しても、表示との不整合を残さない)
                Navigated?.Invoke(this, page.DataContext?.GetType().FullName);
            }

            return true;
        }

        #region Display

        // 指定したページだけが見える状態にする(nullなら何も表示しない)。同じ状態への再実行は何も変えない。
        // キャッシュ有効のページは、初回だけ領域へ追加し、以降はVisual Treeから外さない
        private void Display(Control page, PageCacheMode mode)
        {
            if (page != null && mode == PageCacheMode.Enabled && !_enabledHost.Children.Contains(page))
            {
                page.IsVisible = false;
                _enabledHost.Children.Add(page);
            }

            foreach (var child in _enabledHost.Children)
            {
                child.IsVisible = page != null && mode == PageCacheMode.Enabled && ReferenceEquals(child, page);
            }

            var disabledContent = page != null && mode == PageCacheMode.Disabled ? page : null;
            if (!ReferenceEquals(_disabledHost.Content, disabledContent))
            {
                _disabledHost.Content = disabledContent;
            }
        }

        private bool IsDisplayed(Control page, PageCacheMode mode)
        {
            return mode == PageCacheMode.Enabled
                ? _enabledHost.Children.Contains(page) && page.IsVisible
                    && _enabledHost.Children.Count(c => c.IsVisible) == 1 && _disabledHost.Content == null
                : ReferenceEquals(_disabledHost.Content, page) && !_enabledHost.Children.Any(c => c.IsVisible);
        }

        private bool IsEmpty()
        {
            return _disabledHost.Content == null && !_enabledHost.Children.Any(c => c.IsVisible);
        }

        private string DescribeDisplayed()
        {
            var shown = _disabledHost.Content as Control ?? _enabledHost.Children.FirstOrDefault(c => c.IsVisible);
            return shown?.GetType().FullName ?? "(none)";
        }

        #endregion

        // 失敗時の後始末。表示の復元・新ページの解放・復帰通知は、互いの失敗に影響されないよう
        // 個別に実行し、失敗は呼び出し元へ返す(握りつぶさない)
        private List<Exception> Rollback(Control current, PageCacheMode currentMode, Control page, PageCacheMode mode, bool leftCurrent)
        {
            var errors = new List<Exception>();

            // 表示を旧ページへ戻す
            var restored = current == null ? IsEmpty() : IsDisplayed(current, currentMode);
            if (!restored)
            {
                try
                {
                    Display(current, currentMode);
                    restored = current == null ? IsEmpty() : IsDisplayed(current, currentMode);
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }
            }

            // 新ページは、表示から外れていることを確認できた場合だけ手放す。
            // 表示中のページを破棄しない。キャッシュ有効のページはReleaseが何もしない
            if (!ReferenceEquals(current, page) && !IsDisplayed(page, mode))
            {
                try
                {
                    _pageService.Release(page);
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }
            }

            // 離脱を通知済みなら、復帰を通知する
            if (restored && leftCurrent && current.DataContext is INavigationAware aware)
            {
                try
                {
                    aware.OnNavigatedTo(_lastParameterUsed);
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }
            }

            return errors;
        }
    }
}
