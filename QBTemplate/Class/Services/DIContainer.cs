using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.WindowServices;
using QBTemplate.Contracts.Services;

namespace QBTemplate.Class.Services
{
    [DISingleton<IDIContainer>]
    public class DIContainer : IDIContainer, IDisposable
    {
        #region Fields

        // 重複して破棄されないためのフラグ
        private bool disposedValue;

        #endregion

        #region Properties

        #region Services

        public INavigationService Navigation { get; }

        public IWindowService WindowService { get; }

        public IDialogService Dialog { get; }

        public ISettingService SettingService { get; }

        #endregion

        #endregion

        #region ctor

        public DIContainer(
            INavigationService navigationService,
            IWindowService windowService,
            IDialogService dialogService,
            ISettingService settingService)
        {
            Navigation = navigationService;
            WindowService = windowService;
            Dialog = dialogService;
            SettingService = settingService;

            Initialize();
        }

        #endregion

        #region Methods

        // 設定の読み込みは、失敗時に起動を中止できるよう、メインウィンドウ生成前にAppが明示的に行う
        public void Initialize()
        {
        }

        public void Flush()
        {
            SettingService?.Save();
        }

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
