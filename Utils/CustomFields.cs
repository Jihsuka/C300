using System.Text.Json;
using C300.Models;

namespace C300.Utils;

public static class CustomFields
{
    public static List<CustomFieldValue> Parse(string? text)
    {
        var values = new List<CustomFieldValue>();
        if (string.IsNullOrWhiteSpace(text)) return values;

        foreach (var line in text.Split('\n'))
        {
            var clean = line.Trim();
            if (clean.Length == 0) continue;
            var separator = clean.IndexOf(':');
            if (separator <= 0) continue;
            var key = clean[..separator].Trim();
            var value = clean[(separator + 1)..].Trim();
            if (key.Length == 0) continue;
            values.Add(new CustomFieldValue { Key = key, Value = value });
        }
        return values;
    }

    public static string ToJson(IEnumerable<CustomFieldValue> values)
        => JsonSerializer.Serialize(values.ToList());

    public static List<CustomFieldValue> FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<CustomFieldValue>();
        try
        {
            return JsonSerializer.Deserialize<List<CustomFieldValue>>(json) ?? new List<CustomFieldValue>();
        }
        catch (JsonException)
        {
            return new List<CustomFieldValue>();
        }
    }
}