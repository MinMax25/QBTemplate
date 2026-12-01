using Tomlyn.Serialization;

namespace QBTemplate.Models;

// 保存する項目は Models/SettingDefinitions.toml で定義し、AppSettings.g.cs へ生成する
public sealed partial class AppSettings
{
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
