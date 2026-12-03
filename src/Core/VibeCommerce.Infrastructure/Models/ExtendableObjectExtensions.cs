using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace VibeCommerce.Infrastructure.Models;

/// <summary>
/// Named values stored as one JSON object in <see cref="IExtendableObject.ExtensionData"/> (System.Text.Json; property
/// names are matched case-insensitively, so older data written with different casing still reads).
/// </summary>
public static class ExtendableObjectExtensions
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = null };

    public static T GetData<T>(this IExtendableObject extendableObject, string name)
    {
        CheckNotNull(extendableObject, name);
        var node = Load(extendableObject)?[name];
        return node is null ? default : node.Deserialize<T>(Options);
    }

    public static void SetData<T>(this IExtendableObject extendableObject, string name, T value)
    {
        CheckNotNull(extendableObject, name);
        var json = Load(extendableObject) ?? [];
        if (value is null || EqualityComparer<T>.Default.Equals(value, default))
        {
            json.Remove(name);
        }
        else
        {
            json[name] = JsonSerializer.SerializeToNode(value, Options);
        }

        Save(extendableObject, json);
    }

    public static bool RemoveData(this IExtendableObject extendableObject, string name)
    {
        CheckNotNull(extendableObject, name);
        var json = Load(extendableObject);
        if (json is null || !json.Remove(name))
        {
            return false;
        }

        Save(extendableObject, json);
        return true;
    }

    private static JsonObject Load(IExtendableObject extendableObject) =>
        string.IsNullOrEmpty(extendableObject.ExtensionData)
            ? null
            : JsonNode.Parse(extendableObject.ExtensionData, new JsonNodeOptions { PropertyNameCaseInsensitive = true }) as JsonObject;

    private static void Save(IExtendableObject extendableObject, JsonObject json) =>
        extendableObject.ExtensionData = json.Count == 0 ? null : json.ToJsonString();

    private static void CheckNotNull(IExtendableObject extendableObject, string name)
    {
        ArgumentNullException.ThrowIfNull(extendableObject);
        ArgumentNullException.ThrowIfNull(name);
    }
}
