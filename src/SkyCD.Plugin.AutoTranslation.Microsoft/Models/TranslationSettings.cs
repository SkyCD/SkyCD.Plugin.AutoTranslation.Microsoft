using System.Collections.Generic;
using System.Text.Json.Serialization;
using SkyCD.SDK.Database.Collections;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Models;

internal sealed record TranslationSettings : IModel<string>
{
    public string Id => "settings";
    public string Backend { get; init; } = "azure";
    [JsonPropertyName("azure.apiKey")]
    public string? ApiKey { get; init; }
    [JsonPropertyName("azure.region")]
    public string? Region { get; init; }

    public IReadOnlyDictionary<string, string?> ToDictionary() => new Dictionary<string, string?>
    {
        ["backend"] = Backend,
        ["azure.apiKey"] = ApiKey,
        ["azure.region"] = Region,
    };

    public static TranslationSettings From(IReadOnlyDictionary<string, string?> settings) => new()
    {
        Backend = settings.GetValueOrDefault("backend") ?? "azure",
        ApiKey = settings.GetValueOrDefault("azure.apiKey"),
        Region = settings.GetValueOrDefault("azure.region"),
    };
}
