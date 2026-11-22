using System.ComponentModel;
using libQBAvalonia.Enums;
using QBTemplate.Models;

namespace QBTemplate.Contracts.Services;

public interface ISettingService : INotifyPropertyChanged, IDisposable
{
    #region Properties

    BaseTheme BaseTheme { get; set; }

    string ThemeColor { get; set; }

    string Language { get; set; }

    Pages StartUpPage { get; set; }

    #endregion

    #region Methods

    SettingLoadReport Load();

    void Save();

    #endregion
}
