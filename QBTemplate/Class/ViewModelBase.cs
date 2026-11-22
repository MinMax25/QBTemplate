using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.DialogServices;
using libQBAvalonia.WindowServices;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.ViewModels;

namespace QBTemplate.Class;

public abstract partial class ViewModelBase : ObservableObject, INavigationAware, IDisposable
{
    #region Fields

    private bool disposedValue;

    [ObservableProperty]
    private bool isCommandEnabled = true;

    protected internal IDIContainer DIContainer;

    #endregion

    #region Properties

    #region Services

    protected internal ISettingService SettingService
    {
        get
        {
            return DIContainer?.SettingService;
        }
    }

    protected internal INavigationService Navigation
    {
        get
        {
            return DIContainer?.Navigation;
        }
    }

    protected internal IDialogService Dialog
    {
        get
        {
            return DIContainer?.Dialog;
        }
    }

    protected internal IWindowService WindowService
    {
        get
        {
            return DIContainer?.WindowService;
        }
    }

    #endregion

    #endregion

    #region ctor

    public ViewModelBase()
    {
    }

    public ViewModelBase(IDIContainer dIContainer)
    {
        DIContainer = dIContainer;
    }

    #endregion

    #region Methods

    #region General

    public virtual void OnNavigatedFrom()
    {
    }

    public virtual void OnNavigatedTo(object parameter)
    {
    }

    #endregion

    #region Dispose

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
            }

            disposedValue = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    #endregion

    #endregion
}
