using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.Hosting;
using QBTemplate.Class.Enums;
using QBTemplate.Class.Services;
using QBTemplate.Contracts.Activation;
using QBTemplate.Contracts.Services;
using QBTemplate.Contracts.Views;
using QBTemplate.ViewModels;

namespace QBTemplate.Services
{
    public class ApplicationHostService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly INavigationService _navigationService;
        private readonly IEnumerable<IActivationHandler> _activationHandlers;
        private IShellWindow _shellWindow;

        private readonly ISettingService _settingService;

        public ApplicationHostService(
            IServiceProvider serviceProvider,
            IEnumerable<IActivationHandler> activationHandlers,
            INavigationService navigationService,
            ISettingService settingService)
        {
            _serviceProvider = serviceProvider;
            _activationHandlers = activationHandlers;
            _navigationService = navigationService;
            _settingService = settingService;
        }

        // Windowの生成と表示を行うため、UIスレッド上で呼び出されることを前提とする
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await HandleActivationAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        private async Task HandleActivationAsync()
        {
            var activationHandler = _activationHandlers.FirstOrDefault(h => h.CanHandle());

            if (activationHandler != null)
            {
                await activationHandler.HandleAsync();
            }

            if (_shellWindow != null)
            {
                return;
            }

            // Default activation that navigates to the apps default page
            _shellWindow = _serviceProvider.GetService(typeof(IShellWindow)) as IShellWindow;

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = (Window)_shellWindow;
            }

            _navigationService.Initialize(_shellWindow.GetEnabledPageHost(), _shellWindow.GetDisabledPageHost());
            _shellWindow.ShowWindow();
            _navigationService.NavigateTo(GetViewModelName(_settingService.StartUpPage));
        }

        private string GetViewModelName(Pages page)
        {
            return
                page switch
                {
                    Pages.Page1 => typeof(Page1ViewModel).FullName,
                    Pages.Page2 => typeof(Page2ViewModel).FullName,
                    Pages.Page3 => typeof(Page3ViewModel).FullName,
                    Pages.Page4 => typeof(Page4ViewModel).FullName,
                    Pages.Page5 => typeof(Page5ViewModel).FullName,
                    _ => throw new NotImplementedException(),
                };
        }
    }
}
