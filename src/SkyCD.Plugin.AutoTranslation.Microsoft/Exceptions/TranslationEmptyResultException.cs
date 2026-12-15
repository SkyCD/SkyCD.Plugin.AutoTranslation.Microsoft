namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationEmptyResultException()
    : TranslationRequestException("the service returned an empty result");
