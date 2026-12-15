using System;
using System.Collections.Generic;
using System.Linq;
using IconPacks.Avalonia.Lucide;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Configuration;

internal sealed record TranslationBackend(string Id, string Name, PackIconLucideKind Icon, string Setup,
    string? ApiKeySetting = null, string? SetupKey = null, string? SetupUrl = null, string? SetupLinkKey = null,
    string? Brand = null)
{
    public const string Setting = "backend";
    public const string RegionSetting = "azure.region";

    public static IReadOnlyList<TranslationBackend> All { get; } =
    [
        new("azure", "Microsoft Translator", PackIconLucideKind.LayoutGrid,
            "", "azure.apiKey", TranslationSettingsText.AzureSetup,
            "https://portal.azure.com/#create/Microsoft.CognitiveServicesTextTranslation",
            TranslationSettingsText.AzureSetupLink, Brand: "microsoft")
    ];

    public static TranslationBackend FromSettings(IReadOnlyDictionary<string, string?> settings) =>
        All.FirstOrDefault(backend => backend.Id == settings.GetValueOrDefault(Setting)) ?? All[0];
}
