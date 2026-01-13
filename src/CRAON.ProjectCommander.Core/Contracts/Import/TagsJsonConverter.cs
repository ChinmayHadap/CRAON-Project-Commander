using System.Text.Json;
using System.Text.Json.Serialization;

namespace CRAON.ProjectCommander.Core.Contracts.Import;

public sealed class TagsJsonConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Accept "a,b,c"
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString();
            return Normalize(s);
        }

        // Accept ["a","b"]
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            var tags = new List<string>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;
                if (reader.TokenType == JsonTokenType.String)
                {
                    var t = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(t)) tags.Add(t.Trim());
                }
            }
            return string.Join(", ", tags.Distinct(StringComparer.OrdinalIgnoreCase));
        }

        // Anything else -> null
        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }

    private static string? Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var parts = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(", ", parts.Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
