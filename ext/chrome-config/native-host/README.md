# scrap extension native host

Optional Phase 2 bridge: the Chrome extension calls this host, which runs local `scrap traverse` / `scrap resources` against your normal scrap config (including Dropbox `sites.json`).

## Prerequisites

- `scrap` installed (`dotnet tool install -g scrap`) and on `PATH` or in `~/.dotnet/tools`
- scrap configured with `Scrap:FileSystemType=dropbox` and `Scrap:Sites` pointing at the same path the extension uses (default `/.scrap/sites.json`)

## Install (Windows)

1. Load `ext/chrome-config` as an unpacked extension in `chrome://extensions` and copy its **Extension ID**.
2. From this folder:

```powershell
.\install-host.ps1 -ExtensionId <your-extension-id>
```

For Microsoft Edge:

```powershell
.\install-host.ps1 -ExtensionId <your-extension-id> -Browser Edge
```

3. Reload the extension. In the side panel or options page, use **Ping host** / **scrap traverse**.

## Protocol

Messages are Chrome native-messaging JSON objects:

| `op` | Fields | Effect |
| --- | --- | --- |
| `ping` | — | `{ ok, pong, version }` |
| `traverse` | `siteName` | runs `scrap traverse <siteName>` |
| `resources` | `siteName`, optional `pageUrl` | runs `scrap resources <siteName> [-u pageUrl]` |

Host name: `com.icalvo.scrap.extension` (must match the extension service worker).
