using System.IO;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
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

    #region ctor

    public AboutViewModel()
    {
        var assembly = typeof(App).Assembly;
        ApplicationName = assembly.GetName().Name;
        Version = $"Version {ResolveVersion(assembly)}";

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
