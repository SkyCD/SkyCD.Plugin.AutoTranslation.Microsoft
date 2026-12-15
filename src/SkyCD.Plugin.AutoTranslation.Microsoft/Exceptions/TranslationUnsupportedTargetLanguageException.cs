namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationUnsupportedTargetLanguageException()
    : TranslationRequestException("the target language is not supported by the service");
