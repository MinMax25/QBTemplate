using System.IO;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBTemplate.Views;

namespace QBTemplate.ViewModels;

[DIWindow<About>]
public partial class AboutViewModel : ViewModelBase
{
    #region Fields

    [ObservableProperty]
    private string _license;

    [ObservableProperty]
    private string _applicationName;

    [ObservableProperty]
    private string _version;

    [ObservableProperty]
    private string _copyright = "© 2026 Min Max";

    #endregion

    #region Properties

    // Aboutはモーダル表示で、表示中に言語は切り替わらないため、表示のたびに現在の言語で組み立てる
    public string WindowTitle => string.Format(
        LocalizationManager.Instance["QBTemplate.Resources.MenuHelpAboutCaption"] ?? QBTemplate.Resources.MenuHelpAboutCaption,
        ApplicationName);

    #endregion

    #region ctor

    public AboutViewModel()
    {
        var assembly = typeof(App).Assembly;
        ApplicationName = assembly.GetName().Name;
        Version = string.Format(
            LocalizationManager.Instance["QBTemplate.Resources.About_Version"] ?? QBTemplate.Resources.About_Version,
            ResolveVersion(assembly));

        string path = Path.Combine(AppContext.BaseDirectory, "Resources", "license.txt");
        if (File.Exists(path))
        {
            License = File.ReadAllText(path);
        }
    }

    #endregion

    #region Methods

    #region General

    internal static string ResolveVersion(Assembly assembly)
    {
        var fileVersion = assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
        if (!string.IsNullOrWhiteSpace(fileVersion))
        {
            return fileVersion;
        }

        var informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            return informationalVersion;
        }

        return assembly.GetName().Version?.ToString() ?? "0.0.0.0";
    }

    #endregion

    #endregion
}
