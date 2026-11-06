using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.DialogServices;
using libQBAvalonia.WindowServices;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.ViewModels;

namespace QBTemplate.Class
{
    public abstract partial class ViewModelBase : ObservableObject, INavigationAware, IDisposable
    {
        #region Fields

        // 重複して破棄されないためのフラグ
        private bool disposedValue;

        // コマンドの有効状態
        [ObservableProperty]
        private bool isCommandEnabled = true;

        // 依存サービスを保持するコンテナ
        protected internal IDIContainer DIContainer;

        #endregion

        #region Properties

        #region Services

        // 設定管理サービスへのショートカット
        protected internal ISettingService SettingService
        {
            get
            {
                return DIContainer?.SettingService;
            }
        }

        // ナビゲーションサービスへのショートカット
        protected internal INavigationService Navigation
        {
            get
            {
                return DIContainer?.Navigation;
            }
        }

        // ダイアログサービスへのショートカット
        protected internal IDialogService Dialog
        {
            get
            {
                return DIContainer?.Dialog;
            }
        }

        // ウィンドウ操作サービスへのショートカット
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

        // 画面遷移で離れる際の処理
        public virtual void OnNavigatedFrom()
        {
        }

        // 画面遷移で到達した際の処理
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
}
