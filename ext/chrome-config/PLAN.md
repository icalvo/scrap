# Scrap site-config Chrome extension (Dropbox + hybrid preview)

Canonical design plan for this feature. Continue work from this file (and the code under `ext/chrome-config/`) in any clone or machine.

## Implementation status

| Phase | Status | Location |
| --- | --- | --- |
| Spike: click-to-XPath + Dropbox merge/rev | Done | `lib/xpath.js`, `lib/sites.js`, `lib/dropbox.js`, `spike/test-xpath.html`, `docs/SITES-MERGE.md` |
| Phase 1: MV3 MVP (side panel, preview, Dropbox upsert, presets) | Done | `manifest.json`, `sidepanel/`, `content/`, `background/`, `options/`, `lib/presets.js` |
| Phase 2: Native Messaging host (`traverse` / `resources`) | Done | `native-host/` |
| Docs (README / setup / wiki-oriented page) | Done | `README.md`, `docs/chrome-extension.md` (repo root), main `README.md` + `CHANGELOG.md` |
| Phase 3: Polish | Not started | Conflict UX, multi-page teach, richer `urlPattern` helper, etc. |

## Todos (from original plan)

- [x] Spike: click-to-XPath on sample pages + Dropbox sites.json download/merge/upload with rev
- [x] Phase 1: MV3 side panel + content script + in-page preview + Dropbox upsert + pathFragment presets
- [x] Phase 2: Native Messaging host wrapping scrap traverse/resources against Dropbox config
- [x] Document extension setup (Dropbox app, sites path must match Scrap:Sites)
- [ ] Phase 3 polish (see below)

## Goals

Reduce the hardest part of scrap—authoring `adjacencyXPath` / `resourceXPath` (and a usable `resourceRepository`)—by letting you point-and-click on a live page, see what would be crawled/downloaded, then write the site into the same Dropbox `sites.json` scrap already reads when `Scrap:FileSystemType=dropbox`.

**Chosen architecture:**
- **Persist:** extension ↔ **Dropbox API** (not a scrap write API).
- **Simulate:** **hybrid** — fast in-page preview first; optional fuller preview via **local scrap** (`traverse` / `resources`).

## User flow

```mermaid
flowchart TD
  visit[Visit site in Chrome]
  pickAdj[Pick adjacency links]
  pickRes[Pick resource links]
  inPage[In-page preview graph and URLs]
  saveDraft[Upsert site in Dropbox sites.json]
  scrapPreview[Optional: scrap traverse or resources via native host]
  done[Run scrap normally against Dropbox config]

  visit --> pickAdj --> pickRes --> inPage
  inPage --> saveDraft
  saveDraft --> scrapPreview
  scrapPreview --> done
  saveDraft --> done
```

1. Open a page that represents the crawl root (or any page of the site).
2. Enter **site name**; default `rootUrl` = current origin+path (editable); suggest `urlPattern` from hostname.
3. **Adjacency mode:** click links (or containers) → extension proposes an XPath; highlight all matches; refine (nth, class, id, “same pattern as selected”).
4. **Resource mode:** same for download targets (`img/@src`, `a/@href`, etc.).
5. **In-page preview:** BFS from root using adjacency XPath (depth/page caps); on each page list resource URLs; show tree + counts (no real download).
6. Fill **filesystem** repo defaults (`rootFolder`, simple `pathFragments` preset).
7. **Save to Dropbox:** merge into `sites.json` (add or replace by `name`).
8. **Optional scrap preview:** native host runs `scrap traverse <name>` / `scrap resources …` against the just-saved Dropbox config; show stdout in the side panel.

## How this maps to today’s scrap model

Site shape (unchanged) — see wiki + [`SiteDto`](../../src/Application/SiteDto.cs) / [`SiteDataObject`](../../src/Infrastructure/Repositories/SiteDataObject.cs):

- Required for a scrappable site: `name`, `resourceXPath`, `resourceRepository` (`type: filesystem` + `rootFolder` + `pathFragments`)
- Optional: `rootUrl`, `adjacencyXPath`, `urlPattern`, retries/delays, `resourceType`

Storage scrap already supports with Dropbox FS ([`DropboxFileSystem`](../../src/Infrastructure/FileSystems/DropboxFileSystem.cs)):
- Global user config often at `/.scrap/scrap-user.json`
- Sites path from `Scrap:Sites` (commonly something like `/.scrap/sites.json`)

**Implication:** the extension must use the **same Dropbox account and the same sites file path** scrap is configured to read. v1 settings UI: Dropbox connect + “sites.json path” (default `/.scrap/sites.json`), with a “download current file / show site names” check.

There is **no** site CRUD in scrap CLI today—editing JSON (locally or in Dropbox) is the supported path. The extension becomes the editor; scrap stays the runner.

## Extension shape (Chrome MV3)

| Piece | Role |
| --- | --- |
| **Side panel** (primary UI) | Wizard: identity → adjacency → resources → repo → preview → save |
| **Content script** | Click-to-select, highlight matches, evaluate XPath in the live DOM |
| **Service worker** | Dropbox OAuth (PKCE), sites.json download/merge/upload, talk to native host |
| **Options page** | Dropbox app/path settings, native host status |

**Selector generation (v1 algorithm):**
- From clicked element, build candidate XPaths (id → unique class combo → structural path with `a/@href` or `img/@src` as leaf).
- Rank by: match count on page, stability heuristics (prefer `id`/`data-*` over positional `[n]`).
- User can edit XPath text; live re-highlight.
- Output must be **scrap-compatible XPath** (attribute nodes like `//a/@href`, optional `html:` prefix documented in wiki). Call out risk: browser XPath ≠ HtmlAgilityPack on messy HTML—mitigate with scrap preview step.

**In-page simulation (v1 limits):**
- Cap depth (e.g. 3) and pages (e.g. 50); same-origin only unless user opens tabs.
- Resolve relative hrefs; dedupe URLs.
- Does **not** execute scrap’s C# `pathFragments` or retries—preview is “which URLs,” not final disk paths (except a best-effort path preview for simple presets).

**Dropbox write protocol:**
1. Download `sites.json` (or create `[]`).
2. Parse array; upsert by `name`.
3. Upload with overwrite (`WriteMode.overwrite`).
4. Optimistic concurrency: store Dropbox `rev` from download; if upload conflicts, re-fetch and retry or ask user.

Use a **dedicated Dropbox app** (or reuse scrap’s app key if scopes allow) with files.content.read/write. Tokens stay in `chrome.storage.session` / sync as appropriate; never ship secrets in the repo.

## Optional scrap preview (hybrid second stage)

Native Messaging host (small installed helper, e.g. `scrap-extension-host`):
- Receives `{ op: "traverse"|"resources", siteName, … }`
- Invokes installed `scrap` with the user’s normal env (Dropbox FS already configured)
- Streams stdout back to the extension

**Why this fits Dropbox persist + hybrid simulate:** config truth remains Dropbox; scrap already knows how to read it; extension does not reimplement the crawl engine for the “full” check.

v1 can ship **without** the host (in-page + Dropbox save only) and add the host as phase 2—same overall design. (Both are implemented in-tree; host install is still optional for users.)

## `pathFragments` (hard part)

Full C# fragment authoring in the extension is out of scope for v1 UX.

**v1:** presets only, e.g.
- `resourceUrl.CleanSegments()[^1]`
- `page.Uri.CleanSegments()[^1] + resourceUrl.Extension()`
- `resourceIndex + resourceUrl.Extension()`

Advanced expressions remain hand-edited in JSON (or a later “raw JSON” editor in the side panel).

## Phased delivery

**Phase 0 — Spec / spike (`ext/chrome-config`)**  
Document sites.json merge rules, Dropbox path convention, XPath quirks vs HAP; spike click→XPath on 2–3 real sites.

**Phase 1 — MVP extension**  
Side panel + content script + in-page preview + Dropbox OAuth/load/save upsert. Repo presets. No native host required for basic use.

**Phase 2 — Scrap-backed preview**  
Native messaging host + `traverse`/`resources` output in UI.

**Phase 3 — Polish (remaining)**  
- Clearer Dropbox `rev` conflict UI in the side panel  
- Multi-page “teach” (refine XPath across 2–3 opened pages)  
- Stronger `urlPattern` helper  
- Deep link / wiki page publish from `docs/chrome-extension.md`  
- Optional raw JSON editor for advanced `pathFragments`

## Out of scope (for this design)

- Teaching scrap a new remote CRUD API (unnecessary if Dropbox is source of truth)
- Authoring arbitrary C# `pathFragments` visually
- Running downloads inside Chrome
- Replacing `configure` / local-FS workflows (local-only users keep editing JSON; extension is Dropbox-oriented)

## Success criteria

- From a cold site, produce a scrappable definition scrap accepts (`scrap <name>` with Dropbox FS) without hand-writing XPath.
- In-page preview URL set is directionally the same as `scrap resources` / `traverse` on a simple site; scrap preview available when native host is installed.
- Upsert is idempotent by `name` and does not clobber other sites in the Dropbox file.

## Quick start (elsewhere)

1. Clone this repo; open `ext/chrome-config` as an unpacked extension.
2. Follow [README.md](README.md) for Dropbox redirect URI and sites path.
3. Optional: [native-host/README.md](native-host/README.md) for scrap-backed preview.
4. Continue Phase 3 items above; keep this `PLAN.md` updated if the design changes.
