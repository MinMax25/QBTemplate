using Avalonia.Controls;

namespace QBTemplate.Contracts.Services;

public interface INavigationService
{
    event EventHandler<string> Navigated;

    void Initialize(Panel enabledHost, ContentControl disabledHost);

    bool NavigateTo(string pageKey, object parameter = null);

    void UnsubscribeNavigation();
}
