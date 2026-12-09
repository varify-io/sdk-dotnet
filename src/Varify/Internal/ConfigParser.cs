using System.Text.Json;

namespace Varify.Internal;

/// <summary>
/// The delivery file is input from outside the SDK: anything that doesn't have exactly the expected shape is rejected,
/// as varify-sdk-js and varify-sdk-php do.
/// </summary>
internal static class ConfigParser
{
    /// <exception cref="InvalidConfigException">The body is not JSON or doesn't have the config's shape.</exception>
    public static Config Parse(byte[] json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
        }
        catch (JsonException exception)
        {
            throw new InvalidConfigException("The Varify config is not valid JSON", exception);
        }

        using (document)
        {
            return Config.Of([.. Array(document.RootElement, "experiments").Select(ParseExperiment)]);
        }
    }

    private static Experiment ParseExperiment(JsonElement element) => new(
        PositiveLong(element, "id"),
        String(element, "slug"),
        Bool(element, "tracking_enabled"),
        [.. Array(element, "variations").Select(ParseVariation)]);

    private static Variation ParseVariation(JsonElement element) => new(
        PositiveLong(element, "id"),
        String(element, "slug"),
        Number(element, "traffic_allocation"));

    private static JsonElement.ArrayEnumerator Array(JsonElement element, string key)
    {
        var value = Field(element, key);
        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : throw Invalid(key);
    }

    private static long PositiveLong(JsonElement element, string key)
    {
        var value = Field(element, key);
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) && number > 0
            ? number
            : throw Invalid(key);
    }

    private static string String(JsonElement element, string key)
    {
        var value = Field(element, key);
        if (value.ValueKind == JsonValueKind.String)
        {
            try
            {
                return value.GetString()!;
            }
            // JSON allows an escaped lone surrogate ("\ud800"); GetString refuses to decode it.
            catch (InvalidOperationException)
            {
            }
        }

        throw Invalid(key);
    }

    private static bool Bool(JsonElement element, string key) =>
        Field(element, key).ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw Invalid(key),
        };

    private static double Number(JsonElement element, string key)
    {
        var value = Field(element, key);
        return value.ValueKind == JsonValueKind.Number ? value.GetDouble() : throw Invalid(key);
    }

    private static JsonElement Field(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) ? value : default;

    private static InvalidConfigException Invalid(string key) =>
        new($"The Varify config has an unexpected shape at \"{key}\"");
}

internal sealed class InvalidConfigException(string message, Exception? innerException = null)
    : Exception(message, innerException);
