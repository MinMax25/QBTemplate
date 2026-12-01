using System.ComponentModel;
using QBTemplate.Models;

namespace QBTemplate.Contracts.Services;

// 設定項目は IAppSettingValues(SettingDefinitions.toml から生成)が持つ
public interface ISettingService : IAppSettingValues, INotifyPropertyChanged, IDisposable
{
    #region Methods

    SettingLoadReport Load();

    void Save();

    #endregion
}
