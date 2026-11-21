using libQBAvalonia.Enums;
using QBTemplate.Class.Enums;
using Tomlyn.Serialization;

namespace QBTemplate.Class.Services
{
    // Setting.tomlへ永続化される設定内容そのもの(SettingServiceとは責務を分離する)
    // SettingServiceの公開コンストラクタの引数型として使われるため、DIコンテナ(公開コンストラクタ必須)の
    // 都合上publicとする
    public sealed class AppSettings
    {
        [TomlConverter(typeof(EnumTomlConverter<BaseTheme>))]
        public BaseTheme BaseTheme { get; set; } = BaseTheme.Dark;

        public string ThemeColor { get; set; } = "Steel";

        public string Language { get; set; } = "en-US";

        [TomlConverter(typeof(EnumTomlConverter<Pages>))]
        public Pages StartUpPage { get; set; } = Pages.Page1;
    }

    // TomlynはenumをTOML保存形式(文字列)へ自動変換しないため、
    // "BaseTheme = \"Dark\"" のように文字列として読み書きするための汎用コンバータ
    internal sealed class EnumTomlConverter<TEnum> : TomlConverter<TEnum>
        where TEnum : struct, System.Enum
    {
        // 数値文字列や未定義の名前も受け付けるEnum.Parseではなく、定義済みの名前だけを受け付ける
        public override TEnum Read(TomlReader reader)
        {
            var text = reader.GetString();

            if (!System.Enum.IsDefined(typeof(TEnum), text))
            {
                throw new FormatException($"'{text}' is not a defined value of {typeof(TEnum).Name}.");
            }

            return System.Enum.Parse<TEnum>(text);
        }

        public override void Write(TomlWriter writer, TEnum value) => writer.WriteStringValue(value.ToString());
    }
}
