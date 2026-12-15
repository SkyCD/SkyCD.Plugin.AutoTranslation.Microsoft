namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationMissingApiKeyException(string provider)
    : TranslationRequestException($"enter an API key for {provider} in Options → Translations");
