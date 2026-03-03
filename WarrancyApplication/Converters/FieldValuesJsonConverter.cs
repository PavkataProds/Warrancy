using System.Text.Json;
using System.Text.Json.Serialization;

namespace WarrancyApplication.Converters;

/// <summary>
/// Converts between Dictionary&lt;string, object&gt; on the frontend and a JSON string on the wire.
/// The backend stores FieldValues as a plain string (serialized JSON), so this converter
/// serializes the dictionary to a JSON string when writing, and deserializes a JSON string
/// back to a dictionary when reading.
/// </summary>
public class FieldValuesJsonConverter : JsonConverter<Dictionary<string, object>?>
{
    public override Dictionary<string, object>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        // If the backend returns a JSON string (the stored format), parse it
        if (reader.TokenType == JsonTokenType.String)
        {
            var jsonString = reader.GetString();
            if (string.IsNullOrEmpty(jsonString))
                return null;

            return DeserializeDictionary(jsonString);
        }

        // If it arrives as an object (e.g. from local serialization), read it directly
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            var jsonString = JsonSerializer.Serialize(JsonDocument.ParseValue(ref reader).RootElement);
            return DeserializeDictionary(jsonString);
        }

        return null;
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, object>? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }

        // Serialize the dictionary to a JSON string so the backend receives a plain string
        var jsonString = JsonSerializer.Serialize(value);
        writer.WriteStringValue(jsonString);
    }

    private static Dictionary<string, object>? DeserializeDictionary(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var result = new Dictionary<string, object>();

            foreach (var property in doc.RootElement.EnumerateObject())
            {
                result[property.Name] = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString()!,
                    JsonValueKind.Number => property.Value.GetDecimal(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    _ => property.Value.GetRawText()
                };
            }

            return result;
        }
        catch
        {
            return null;
        }
    }
}
