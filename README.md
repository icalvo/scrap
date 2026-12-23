[![Build status](https://github.com/icalvo/scrap/actions/workflows/PullRequest.yml/badge.svg)](https://github.com/icalvo/scrap/actions/workflows/PullRequest.yml)
![Nuget](https://img.shields.io/nuget/v/scrap)
![Nuget (with prereleases)](https://img.shields.io/nuget/vpre/scrap?label=nuget%20pre)

# 🐾 scrap
**scrap** is a general purpose web scraper.

A scraping process walks through the structure of a web site and downloads specific resources from it. The resources could be images, PDF documents, videos, or text elements within the HTML files.

## Installation

Requires the [.NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) or [.NET 11](https://dotnet.microsoft.com/download/dotnet/11.0) SDK/runtime.

```
> dotnet tool install --global scrap
```
After installing, invoke it a first time with `scrap config` in order to make the initial configuration.

## Uninstallation

```
> dotnet tool install --global scrap
```
After uninstalling, the global configuration file (stored under the user profile folder at `.scrap/scrap-user.json`) will NOT be deleted.

## Configuration and usage
Please head to the [wiki page](https://github.com/icalvo/scrap/wiki) to find documentation on configuration and usage.

### Visual site setup (Chrome extension)

Authoring adjacency/resource XPath by hand is the hardest part of setup. The **scrap site-config** Chrome extension (in [`ext/chrome-config`](ext/chrome-config)) lets you:

1. Point-and-click links on a live page to propose XPath
2. Run an in-page crawl preview (and optionally `scrap traverse` / `resources` via a native host)
3. Upsert the site into Dropbox `sites.json` (same file scrap uses when `Scrap:FileSystemType=dropbox`)

See [`ext/chrome-config/README.md`](ext/chrome-config/README.md) for install steps (unpacked extension, Dropbox redirect URI, sites path must match `Scrap:Sites`).
