using libQBAvalonia.DialogServices;
using libQBAvalonia.WindowServices;
using QBTemplate.Contracts.Services;
using QBTemplate.Services;

namespace QBTemplate.Contracts.Services;

public interface IDIContainer
{
    #region Properties

    #region Services

    INavigationService Navigation { get; }

    IDialogService Dialog { get; }

    IWindowService WindowService { get; }

    ISettingService SettingService { get; }

    #endregion

    #endregion

    #region Methods

    void Initialize();

    void Flush();

    #endregion
}
