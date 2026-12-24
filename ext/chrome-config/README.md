# scrap site-config Chrome extension

Visually author scrap site definitions (adjacency + resource XPath), run an in-page crawl preview, optionally call local `scrap traverse` / `resources`, and **upsert** into Dropbox `sites.json` — the same file scrap reads when `Scrap:FileSystemType=dropbox`.

**Design plan (continue elsewhere):** [PLAN.md](PLAN.md)

## Architecture

| Layer | Role |
| --- | --- |
| Side panel | Wizard UI |
| Content scripts | Click-to-XPath, highlight, in-page BFS preview |
| Service worker | Dropbox OAuth (PKCE), sites.json merge/upload, native messaging |
| Native host (optional) | Runs `scrap traverse` / `scrap resources` |

Persist path: **Dropbox API** (not a scrap write API).  
Simulate: **hybrid** — in-page first; scrap via native host when installed.

## Load the extension

1. Open `chrome://extensions`, enable **Developer mode**.
2. **Load unpacked** → select this folder (`ext/chrome-config`).
3. Pin the action; click it to open the **side panel**.
4. Open **Options**, copy the **Redirect URI**, and add it to your [Dropbox App Console](https://www.dropbox.com/developers/apps) (the default app key matches scrap’s embedded key `0lemimx20njvqt2` — you may use a dedicated app instead).
5. Set **sites.json path** to the same value as scrap `Scrap:Sites` (default `/.scrap/sites.json`).
6. **Connect** Dropbox, then use the side panel on a real site tab.

## Dropbox ↔ scrap alignment

scrap with Dropbox filesystem:

- Global config often at `/.scrap/scrap-user.json`
- Sites file from `Scrap:Sites` (commonly `/.scrap/sites.json`)

The extension must use the **same Dropbox account** and **same sites path**. After saving a site from the extension, run:

```text
scrap <name>
```

(or `scrap traverse <name>` / `scrap resources <name> -u <pageUrl>`).

## In-page preview limits

- Same-origin fetches only (caps on depth/pages)
- Does not evaluate C# `pathFragments` (presets only for save)
- Browser XPath can differ from HtmlAgilityPack; use scrap preview when unsure

## Native host (Phase 2)

See [native-host/README.md](native-host/README.md).

## XPath spike

Open [spike/test-xpath.html](spike/test-xpath.html) to exercise candidate XPath generation without Dropbox.

## Site JSON shape

Unchanged from scrap — see the [Sites Configuration wiki](https://github.com/icalvo/scrap/wiki/Scrap-Sites-Configuration). Upsert is by `name`; other sites in the file are preserved. Optimistic concurrency uses Dropbox `rev` when present.
