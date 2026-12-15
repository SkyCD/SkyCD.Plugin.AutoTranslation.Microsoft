namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationUnexpectedResultCountException()
    : TranslationRequestException("the service returned an unexpected number of results");
