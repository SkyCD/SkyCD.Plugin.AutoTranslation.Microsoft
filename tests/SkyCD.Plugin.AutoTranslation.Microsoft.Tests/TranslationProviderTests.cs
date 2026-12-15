using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Microsoft;
using SkyCD.Plugin.AutoTranslation.Microsoft.Configuration;
using SkyCD.Plugin.AutoTranslation.Microsoft.Translation;
using Xunit;

namespace SkyCD.Plugin.AutoTranslation.Microsoft.Tests;

public sealed class TranslationProviderTests
{
    [Theory]
    [InlineData("azure", "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&to=lt&from=en")]
    public async Task ExplicitMethodUsesItsSavedCredentials(string backend, string endpoint)
    {
        using var client = new HttpClient(new TranslationHandler(endpoint));
        var settings = new Dictionary<string, string?>
        {
            ["backend"] = "azure",
            [$"{backend}.apiKey"] = "test-key",
            ["azure.region"] = "westeurope"
        };
        var method = TranslationBackend.All.Single(candidate => candidate.Id == backend);

        var result = await new TranslationClient(httpClient: client).TranslateAsync(
            settings, ["Story"], "en", "lt", CancellationToken.None, method);

        Assert.Equal("Istorija", Assert.Single(result));
    }

    [Theory]
    [InlineData("azure", "[{\"translations\":[{\"text\":\"\"}]}]")]
    [InlineData("azure", "[{\"translations\":[{\"text\":\"   \"}]}]")]
    public async Task ProviderRejectsBlankTranslationResults(string backend, string response)
    {
        using var client = new HttpClient(new FixedResponseHandler(response));
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Hello world"], "de", CancellationToken.None));

        Assert.Contains("service returned an empty result", exception.Message);
    }

    [Fact]
    public async Task MicrosoftProviderRejectsMissingTranslationEntry()
    {
        using var client = new HttpClient(new FixedResponseHandler("[{\"translations\":[]}]"));
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = "azure",
            ["azure.apiKey"] = "test-key"
        });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Hello world"], "de", CancellationToken.None));

        Assert.Contains("service returned an empty result", exception.Message);
    }

    [Theory]
    [InlineData("azure", 26000, 'a', 2, 2)]
    public async Task ProviderBatchesWithinRequestLimitsInOrder(
        string backend, int length, char character, int count, int expectedRequests)
    {
        using var handler = new RequestLimitHandler();
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });
        var values = Enumerable.Range(0, count).Select(index => index + new string(character, length)).ToArray();

        var translated = await provider.TranslateAsync(values, "lt", CancellationToken.None);

        Assert.Equal(Enumerable.Range(0, count).Select(index => index.ToString(CultureInfo.InvariantCulture)), translated);
        Assert.Equal(expectedRequests, handler.RequestCount);
    }

    [Theory]
    [InlineData("azure", 50_001)]
    public async Task IndividuallyOversizedValueFailsBeforeSending(string backend, int length)
    {
        using var handler = new RequestLimitHandler();
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var failure = await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            provider.TranslateAsync([new string('a', length)], "lt", CancellationToken.None));

        Assert.Contains("request limit", failure.Message);
        Assert.Equal(0, handler.RequestCount);
    }


    private sealed class RequestLimitHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            var bytes = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            using var json = JsonDocument.Parse(bytes);
            var values = json.RootElement.EnumerateArray().Select(item => item.GetProperty("Text").GetString()!).ToArray();
            if (values.Sum(value => value.Length) > 50_000)
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            var response = JsonSerializer.Serialize(values.Select(value => new { translations = new[] { new { text = value[..1] } } }));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) };
        }
    }

    private sealed class TranslationHandler(string endpoint) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(endpoint, request.RequestUri!.AbsoluteUri);
            using var body = JsonDocument.Parse(request.Content!.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult());
            var root = body.RootElement;
            Assert.Equal("test-key", Assert.Single(request.Headers.GetValues("Ocp-Apim-Subscription-Key")));
            Assert.Equal("westeurope", Assert.Single(request.Headers.GetValues("Ocp-Apim-Subscription-Region")));
            Assert.Equal("Story", root[0].GetProperty("Text").GetString());
            var response = """[{"translations":[{"text":"Istorija","to":"lt"}]}]""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
        }
    }

    private sealed class FixedResponseHandler(string response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
    }
}
