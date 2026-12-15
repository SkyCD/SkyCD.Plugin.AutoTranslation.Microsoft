using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Microsoft.Configuration;
using SkyCD.Plugin.AutoTranslation.Microsoft.Exceptions;
using SkyCD.Plugin.AutoTranslation.Microsoft.Parsing;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Translation;

internal sealed class TranslationClient(HttpClient? httpClient = null)
{
    private const int BatchLimit = 25;
    private const int AzureCharacterLimit = 50_000;


    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly HttpClient client = httpClient ?? Client;

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyDictionary<string, string?> current,
        IReadOnlyList<string> values, string? sourceLanguage, string language, CancellationToken cancellationToken,
        TranslationBackend? backend = null)
    {
        if (values.Count == 0)
        {
            return [];
        }

        var selected = backend ?? TranslationBackend.FromSettings(current);
        var key = selected.ApiKeySetting is { } keySetting
            ? current.GetValueOrDefault(keySetting)?.Trim() ?? string.Empty
            : string.Empty;
        if (selected.ApiKeySetting is not null && string.IsNullOrWhiteSpace(key))
        {
            throw new TranslationMissingApiKeyException(selected.Name);
        }

        var translated = new List<string>(values.Count);
        var region = current.GetValueOrDefault(TranslationBackend.RegionSetting)?.Trim();
        foreach (var batch in GetBatches(values, selected))
        {
            using var request = CreateRequest(batch, sourceLanguage, language, key, region);
            try
            {
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    if (TranslationProviderErrorClassifier.IsUnsupportedTargetLanguage(response.StatusCode, errorBody))
                    {
                        throw new TranslationUnsupportedTargetLanguageException();
                    }
                }

                response.EnsureSuccessStatusCode();
                using var result = await response.Content.ReadFromJsonAsync<JsonDocument>(
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                var root = result!.RootElement;
                var items = root;
                if (items.GetArrayLength() != batch.Length)
                {
                    throw new TranslationUnexpectedResultCountException();
                }

                foreach (var item in items.EnumerateArray())
                {
                    if (!item.TryGetProperty("translations", out var translations) ||
                        translations.ValueKind != JsonValueKind.Array || translations.GetArrayLength() == 0)
                    {
                        throw new TranslationEmptyResultException();
                    }

                    var value = translations[0].GetProperty("text");

                    if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                    {
                        throw new TranslationEmptyResultException();
                    }

                    translated.Add(value.GetString()!);
                }
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TranslationTimeoutException(exception);
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException)
            {
                throw new TranslationServiceFailureException(exception);
            }
        }

        return translated;
    }

    private static IEnumerable<string[]> GetBatches(
        IReadOnlyList<string> values, TranslationBackend backend) =>
        // Azure counts UTF-16 code units, including both halves of a surrogate pair.
        BatchBySize(values, backend.Name, AzureCharacterLimit, 0, static value => value.Length);

    private static IEnumerable<string[]> BatchBySize(
        IReadOnlyList<string> values, string backendName, int limit, int baseSize,
        Func<string, int> measure, int separatorSize = 0)
    {
        var batch = new List<string>(BatchLimit);
        var size = baseSize;
        foreach (var value in values)
        {
            var valueSize = measure(value);
            if (valueSize > limit - baseSize)
            {
                throw new TranslationValueSizeLimitException(backendName);
            }

            var separator = batch.Count > 0 ? separatorSize : 0;
            if (batch.Count == BatchLimit || valueSize > limit - size - separator)
            {
                yield return batch.ToArray();
                batch.Clear();
                size = baseSize;
                separator = 0;
            }

            batch.Add(value);
            size += valueSize + separator;
        }

        if (batch.Count > 0) yield return batch.ToArray();
    }

    private static HttpRequestMessage CreateRequest(string[] batch, string? sourceLanguage, string language,
        string key, string? region)
    {
        var endpoint = "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&to=" +
                       Uri.EscapeDataString(language) +
                       (sourceLanguage is null ? "" : "&from=" + Uri.EscapeDataString(sourceLanguage));
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("Ocp-Apim-Subscription-Key", key);
        if (!string.IsNullOrWhiteSpace(region))
        {
            request.Headers.Add("Ocp-Apim-Subscription-Region", region);
        }

        request.Content = JsonContent.Create(batch.Select(value => new { Text = value }).ToArray(),
            options: new JsonSerializerOptions());
        return request;
    }
}
