using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dispatch.Core.Extensions;

internal sealed class BooleanStringConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString();
            if (bool.TryParse(s, out var result)) return result;
            if (s is "1") return true;
            if (s is "0") return false;
            throw new JsonException($"Cannot convert '{s}' to bool.");
        }
        return reader.GetBoolean();
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
        => writer.WriteBooleanValue(value);
}
