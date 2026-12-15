using System;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal sealed class TranslationServiceFailureException(Exception innerException)
    : TranslationRequestException("the service request did not complete successfully", innerException);
