# scrap site-config Chrome extension

This document mirrors setup guidance for the unpacked extension under [`ext/chrome-config`](../ext/chrome-config). Prefer that folder’s README for day-to-day use; this page is linked from the main project README for discoverability (suitable to paste into the GitHub wiki).

## Why

Configuring each site’s `adjacencyXPath` and `resourceXPath` is the hardest part of using scrap. The extension lets you pick elements on a live page, preview which URLs would be crawled/downloaded, and write the definition into Dropbox `sites.json`.

## Requirements

- Chrome or Edge (Manifest V3)
- Dropbox app with the extension redirect URI registered (`chrome.identity.getRedirectURL()` from Options)
- scrap configured with `Scrap:FileSystemType=dropbox` and `Scrap:Sites` equal to the extension’s sites path (default `/.scrap/sites.json`)

## Install

1. `chrome://extensions` → Developer mode → Load unpacked → `ext/chrome-config`
2. Options → copy Redirect URI into Dropbox app settings
3. Connect Dropbox; confirm sites path
4. Open a site tab → side panel → pick adjacency/resources → preview → Save

## Optional scrap preview

Install the native host ([`ext/chrome-config/native-host/README.md`](../ext/chrome-config/native-host/README.md)) so the side panel can run `scrap traverse` / `scrap resources` against the Dropbox-backed config.

## Related

- [Full design plan](../ext/chrome-config/PLAN.md) (architecture, phases, remaining work)
- [Sites Configuration wiki](https://github.com/icalvo/scrap/wiki/Scrap-Sites-Configuration)
- [Merge rules](../ext/chrome-config/docs/SITES-MERGE.md)
