using System;
using System.Buffers;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VibeCommerce.Infrastructure.Json;

/// <summary>
/// System.Text.Json settings of the app (Newtonsoft.Json is gone). Both option sets read leniently, like the
/// former Newtonsoft code: property names case-insensitively, numbers and booleans from strings, "" as null for
/// nullable values, enums by name or number, numbers or booleans into string properties.
/// </summary>
public static class VibeJson
{
    /// <summary>
    /// Data the app stores (settings JSON, checkout shipping data, widget settings…) or exchanges with gateways:
    /// property names as declared (PascalCase, as Newtonsoft wrote them), non-ASCII text unescaped.
    /// Not for JSON embedded in HTML (it does not escape &lt; &gt; &amp;).
    /// </summary>
    public static readonly JsonSerializerOptions Default = CreateStorage();

    /// <summary>JSON written to or read from the browser and API clients (camelCase, HTML-safe escaping).</summary>
    public static readonly JsonSerializerOptions Web = CreateWeb();

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Default);

    /// <summary>The value, or default when <paramref name="json"/> is null or blank.</summary>
    public static T Deserialize<T>(string json) => string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, Default);

    /// <summary>
    /// MVC/minimal API settings of the hosts, matching the former Newtonsoft camel-case output: camelCase
    /// properties and dictionary keys, enums as numbers, reference cycles skipped instead of failing.
    /// </summary>
    public static void ConfigureWeb(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
        options.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.ReadCommentHandling = JsonCommentHandling.Skip;
        options.AllowTrailingCommas = true;
        // Vietnamese and other non-ASCII text unescaped (as Newtonsoft wrote it); < > & ' still escaped, so the JSON stays safe in HTML.
        options.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        AddLenientConverters(options);
    }

    private static JsonSerializerOptions CreateStorage()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            // Entity snapshots (order history) may contain navigation cycles.
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        AddLenientConverters(options);
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }

    private static JsonSerializerOptions CreateWeb()
    {
        var options = new JsonSerializerOptions();
        ConfigureWeb(options);
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }

    private static void AddLenientConverters(JsonSerializerOptions options)
    {
        options.Converters.Add(new LenientStringConverter());
        options.Converters.Add(new LenientBooleanConverter());
        options.Converters.Add(new LenientEnumConverterFactory());
        options.Converters.Add(new EmptyStringAsNullConverterFactory());
    }
}

/// <summary>Reading gateway responses with JsonNode.</summary>
public static class JsonNodeExtensions
{
    /// <summary>The node as text: a JSON string's value, a number's or boolean's literal, null when missing.</summary>
    public static string Text(this System.Text.Json.Nodes.JsonNode node) => node switch
    {
        null => null,
        System.Text.Json.Nodes.JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        _ => node.ToJsonString()
    };
}

/// <summary>Strings also accept JSON numbers and booleans (written as their text).</summary>
public sealed class LenientStringConverter : JsonConverter<string>
{
    public override bool HandleNull => false;

    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.String => reader.GetString(),
        JsonTokenType.Number => reader.HasValueSequence ? System.Text.Encoding.UTF8.GetString(reader.ValueSequence.ToArray()) : System.Text.Encoding.UTF8.GetString(reader.ValueSpan),
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        _ => throw new JsonException($"Cannot read {reader.TokenType} as a string.")
    };

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
}

/// <summary>Booleans also accept "true"/"false" (any case) and 1/0.</summary>
public sealed class LenientBooleanConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.True => true,
        JsonTokenType.False => false,
        JsonTokenType.String when bool.TryParse(reader.GetString(), out var value) => value,
        JsonTokenType.Number when reader.TryGetInt64(out var number) => number != 0,
        _ => throw new JsonException($"Cannot read {reader.TokenType} as a boolean.")
    };

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) => writer.WriteBooleanValue(value);
}

/// <summary>Enums read from a number or a name (case-insensitive) and are written as numbers, like Newtonsoft's defaults.</summary>
public sealed class LenientEnumConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(LenientEnumConverter<>).MakeGenericType(typeToConvert));

    private sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
    {
        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var number))
            {
                return (TEnum)Enum.ToObject(typeof(TEnum), number);
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                var text = reader.GetString();
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric))
                {
                    return (TEnum)Enum.ToObject(typeof(TEnum), numeric);
                }

                if (Enum.TryParse<TEnum>(text, ignoreCase: true, out var named))
                {
                    return named;
                }
            }

            throw new JsonException($"Cannot read {reader.TokenType} as {typeof(TEnum).Name}.");
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(Convert.ToInt64(value, CultureInfo.InvariantCulture));
    }
}

/// <summary>Nullable value types (numbers, dates, ids, enums…) read "" as null, as form-driven clients often send it.</summary>
public sealed class EmptyStringAsNullConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => Nullable.GetUnderlyingType(typeToConvert) is { } inner && inner != typeof(bool) && inner != typeof(char);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(EmptyStringAsNullConverter<>).MakeGenericType(Nullable.GetUnderlyingType(typeToConvert)));

    private sealed class EmptyStringAsNullConverter<T> : JsonConverter<T?> where T : struct
    {
        public override bool HandleNull => true;

        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null || (reader.TokenType == JsonTokenType.String && reader.ValueTextEquals(""u8)))
            {
                return null;
            }

            return JsonSerializer.Deserialize<T>(ref reader, options);
        }

        public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
            {
                JsonSerializer.Serialize(writer, value.Value, options);
            }
            else
            {
                writer.WriteNullValue();
            }
        }
    }
}
