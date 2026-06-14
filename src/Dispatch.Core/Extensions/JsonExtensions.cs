using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dispatch.Core.Extensions;

public static class JsonExtensions
{
    private static readonly JsonSerializerOptions _opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal static readonly JsonSerializerOptions ArgsDeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters =
        {
            new JsonStringEnumConverter(),
            new BooleanStringConverter()
        }
    };

    public static string ToJson<T>(this T item) => JsonSerializer.Serialize(item, _opts);

    public static T? DeserializeJson<T>(this string json) => JsonSerializer.Deserialize<T>(json, _opts);
}
