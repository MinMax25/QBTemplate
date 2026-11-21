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

        // 設定の読み込み。起動を継続できる範囲の事象は戻り値で、
        // 読み取り不能・バックアップ失敗はSettingStoreExceptionの派生例外で通知する
        SettingLoadReport Load();

        // 設定の保存。失敗時はSettingSaveExceptionを投げる。Loadが完了していない場合は、
        // 既定値で原本を上書きしないよう何もしない
        void Save();

        #endregion
    }
}
