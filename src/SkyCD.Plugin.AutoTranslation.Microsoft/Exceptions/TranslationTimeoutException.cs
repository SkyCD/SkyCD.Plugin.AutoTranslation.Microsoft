using System;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationTimeoutException(Exception innerException)
    : TranslationRequestException("the service request timed out", innerException);
