using libQBAvalonia.Enums;
using QBTemplate.Class.Enums;
using Tomlyn.Serialization;

namespace QBTemplate.Class.Services;

public sealed class AppSettings
{
    [TomlConverter(typeof(EnumTomlConverter<BaseTheme>))]
    public BaseTheme BaseTheme { get; set; } = BaseTheme.Dark;

    public string ThemeColor { get; set; } = "Steel";

    public string Language { get; set; } = "en-US";

    [TomlConverter(typeof(EnumTomlConverter<Pages>))]
    public Pages StartUpPage { get; set; } = Pages.Page1;
}

internal sealed class EnumTomlConverter<TEnum> : TomlConverter<TEnum>
    where TEnum : struct, System.Enum
{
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
