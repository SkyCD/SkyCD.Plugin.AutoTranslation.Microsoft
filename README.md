[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Microsoft Translator

Automatic translation lets SkyCD turn text written in one language into another. This plugin
connects SkyCD to [Azure Translator](https://azure.microsoft.com/en-us/products/ai-services/translator),
Microsoft's cloud translation service, so any SkyCD feature or plugin that can translate text can
use it. Translation happens online, so it needs an Azure account and an API key (the secret string
that authorizes your requests to the service). Requests use your resource's quota and may incur
charges.

![The Microsoft Translator page in SkyCD Options: method picker, setup link, API key field with a Test button, and a region field](.github/images/SkyCD.Plugin.AutoTranslation.Microsoft-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Microsoft Translator" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.AutoTranslation.Microsoft.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/releases).
2. A `.nupkg` file is a ZIP archive; extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Quick start

1. In SkyCD, open **Options** and select **Auto Translators → Microsoft Translator** in the left
   list.
2. Create a Translator resource in the [Azure portal](https://portal.azure.com/#create/Microsoft.CognitiveServicesTextTranslation).
   It requires an Azure subscription with billing enabled. The plugin page also links to the
   resource creation form.
3. Copy one of the resource's keys into **API key**. Enter the resource region only if your
   resource uses one.
4. Select **Test**. SkyCD sends a short sample translation request and reports whether the
   provider accepted it. The test may use your quota or incur charges.
5. Select **Save**. Any SkyCD feature or plugin that offers translation now lists Microsoft
   Translator as a translation method; choose it there.

## Configuration

The plugin adds one page under **Options → Auto Translators**:

- **Method**: the translation provider SkyCD should use. Microsoft Translator, backed by Azure,
  is the only method this plugin provides.
- **API key**: a key from your Azure Translator resource. It is required; translation fails with a
  prompt to enter the key under **Options → Auto Translators** when it is missing.
- **Region**: optional. The plugin sends the region with each request only when the field is
  filled in. Leave it empty unless your resource requires a region.
- **Test**: sends a short sample translation to the service. The result message distinguishes a
  successful translation, a rejected request (check the key, account permissions and region), a
  usage or rate limit, a network problem, and a timeout.

## Limits

- Each request carries at most 25 text values and stays under a 50,000-character limit. A single
  value larger than the limit fails with an error instead of being translated.
- Requests time out after 20 seconds.
- Translation needs an internet connection; there is no offline fallback.
- When the service does not support the target language or returns an empty result, SkyCD shows a
  specific error message.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.Microsoft/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at
  `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout);
  restore requires access to the SkyCD GitHub Packages feed.
- Build and test: `dotnet build SkyCD.Plugin.AutoTranslation.Microsoft.slnx -c Release` and
  `dotnet test SkyCD.Plugin.AutoTranslation.Microsoft.slnx -c Release --no-build`.