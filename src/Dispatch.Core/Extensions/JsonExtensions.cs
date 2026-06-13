using System.Text.Json;

namespace Dispatch.Core.Extensions;

public static class JsonExtensions
{
    private static readonly JsonSerializerOptions _opts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public static string ToJson<T>(this T item) => JsonSerializer.Serialize(item, _opts);

    public static T? DeserializeJson<T>(this string json) => JsonSerializer.Deserialize<T>(json, _opts);
}
