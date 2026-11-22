using libQBAvalonia.DialogServices;
using libQBAvalonia.WindowServices;
using QBTemplate.Contracts.Services;

namespace QBTemplate.Class.Services;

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
