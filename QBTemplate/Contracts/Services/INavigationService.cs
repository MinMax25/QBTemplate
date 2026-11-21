using Avalonia.Controls;

namespace QBTemplate.Contracts.Services
{
    public interface INavigationService
    {
        event EventHandler<string> Navigated;

        // enabledHost:キャッシュ有効のページを保持する領域 / disabledHost:キャッシュ無効のページを表示する領域
        void Initialize(Panel enabledHost, ContentControl disabledHost);

        bool NavigateTo(string pageKey, object parameter = null);

        // 表示中のページを手放し、表示領域との関連付けを解除する
        void UnsubscribeNavigation();
    }
}
