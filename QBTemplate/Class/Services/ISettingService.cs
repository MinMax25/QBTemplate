using System.ComponentModel;
using libQBAvalonia.Enums;
using QBTemplate.Class.Enums;

namespace QBTemplate.Class.Services
{
    public interface ISettingService : INotifyPropertyChanged, IDisposable
    {
        #region Properties

        // ベーステーマ (Dark/Light)
        BaseTheme BaseTheme { get; set; }

        // アクセントカラー
        string ThemeColor { get; set; }

        // 言語設定 (カルチャコード。例: "en-US", "ja-JP", "zh-TW")
        string Language { get; set; }

        // 起動時に表示するページ
        Pages StartUpPage { get; set; }

        #endregion

        #region Methods

        // 設定の読み込み
        void Load();

        // 設定の保存
        void Save();

        #endregion
    }
}
