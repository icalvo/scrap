# sites.json merge rules (extension)

## File format

- JSON **array** of site objects (scrap `MemorySiteRepository` / wiki schema).
- Default Dropbox path: `/.scrap/sites.json` (must match scrap `Scrap:Sites`).

## Upsert

1. Download file (or treat missing as `[]`).
2. Find object with the same `name`.
3. If found: shallow-merge patch fields onto the existing object (preserves unknown keys).
4. If not found: append.
5. Upload with Dropbox mode `update` + `rev` when a rev was returned on download; on conflict, re-download once and retry with overwrite semantics after merge.
6. Never delete other sites in the array as part of a normal save.

## Required fields for a scrappable site

- `name`
- `resourceXPath`
- `resourceRepository` with `type: "filesystem"`, `rootFolder`, non-empty `pathFragments`

Optional: `rootUrl`, `adjacencyXPath`, `urlPattern`, retries, `resourceType`.

## XPath notes vs scrap

- Prefer attribute leaves: `//a/@href`, `//img/@src` (matches scrap wiki examples).
- Browser `document.evaluate` may disagree with HtmlAgilityPack on broken HTML; confirm with `scrap traverse` / `resources` when the native host is installed.
