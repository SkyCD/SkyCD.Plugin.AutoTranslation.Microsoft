using System;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;

internal abstract class TranslationRequestException(string reason, Exception? inner = null)
    : InvalidOperationException($"Translation failed: {reason}", inner);
