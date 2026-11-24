using System.Text.Json.Serialization;

namespace QBTemplate.Models;

[JsonConverter(typeof(JsonStringEnumConverter<Pages>))]
public enum Pages
{
    TextInput,
    Selection,
    Buttons,
    Collections,
    Layout,
    Dialogs,
    Progress,
    Settings
}
