(function () {
  "use strict";

  const $ = (id) => document.getElementById(id);

  async function activeTab() {
    const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
    return tab;
  }

  async function sendToActiveTab(message) {
    const tab = await activeTab();
    if (!tab?.id) {
      throw new Error("No active tab");
    }
    try {
      return await chrome.tabs.sendMessage(tab.id, message);
    } catch {
      await chrome.scripting.executeScript({
        target: { tabId: tab.id },
        files: ["lib/xpath.js", "content/picker.js", "content/preview.js"]
      });
      return chrome.tabs.sendMessage(tab.id, message);
    }
  }

  async function bg(type, payload = {}) {
    return chrome.runtime.sendMessage({ type, ...payload });
  }

  function setText(id, text) {
    $(id).textContent = text || "";
  }

  async function useCurrentPage() {
    const tab = await activeTab();
    if (!tab?.url) {
      return;
    }
    $("rootUrl").value = tab.url.split("#")[0];
    try {
      $("urlPattern").value = new URL(tab.url).hostname;
    } catch {
      /* ignore */
    }
    if (!$("name").value) {
      try {
        $("name").value = new URL(tab.url).hostname.replace(/\./g, "-");
      } catch {
        /* ignore */
      }
    }
    if (!$("rootFolder").value) {
      $("rootFolder").value = `./downloads/${$("name").value || "site"}`;
    }
  }

  async function startPick(mode) {
    await sendToActiveTab({ type: "scrap/start-pick", mode });
    setText(
      mode === "adjacency" ? "adjacencyMeta" : "resourceMeta",
      `Picking ${mode}… click an element on the page.`
    );
  }

  async function applyPickToFields() {
    const res = await bg("scrap/get-last-pick");
    const pick = res.lastPick;
    if (!pick?.xpath) {
      return;
    }
    if (pick.mode === "adjacency") {
      $("adjacencyXPath").value = pick.xpath;
      setText(
        "adjacencyMeta",
        `${pick.matchCount} matches · ${pick.urls?.length || 0} URLs on this page`
      );
    } else {
      $("resourceXPath").value = pick.xpath;
      setText(
        "resourceMeta",
        `${pick.matchCount} matches · ${pick.urls?.length || 0} URLs on this page`
      );
    }
  }

  async function highlight(which) {
    const xpath = which === "adjacency" ? $("adjacencyXPath").value : $("resourceXPath").value;
    const res = await sendToActiveTab({ type: "scrap/highlight-xpath", xpath });
    setText(
      which === "adjacency" ? "adjacencyMeta" : "resourceMeta",
      res.ok
        ? `${res.matchCount} matches · ${(res.urls || []).length} URLs`
        : res.error || "Highlight failed"
    );
  }

  async function runPreview() {
    $("previewOut").textContent = "Running…";
    const res = await sendToActiveTab({
      type: "scrap/in-page-preview",
      rootUrl: $("rootUrl").value || undefined,
      adjacencyXPath: $("adjacencyXPath").value || undefined,
      resourceXPath: $("resourceXPath").value || undefined,
      maxDepth: Number($("maxDepth").value) || 3,
      maxPages: Number($("maxPages").value) || 50
    });
    if (!res.ok) {
      $("previewOut").textContent = res.error || "Preview failed";
      return;
    }
    const r = res.result;
    const lines = [
      `Pages: ${r.pageCount}`,
      `Resources: ${r.resourceCount}`,
      "",
      "Resource URLs (sample):",
      ...r.resources.slice(0, 40).map((u) => `  ${u}`),
      r.resources.length > 40 ? `  … +${r.resources.length - 40} more` : "",
      "",
      "Pages:"
    ];
    for (const p of r.pages.slice(0, 20)) {
      lines.push(
        `- [d${p.depth}] ${p.url}${p.error ? ` ERROR ${p.error}` : ""}${p.skipped ? ` (${p.reason})` : ""}`
      );
      lines.push(`    adj=${p.adjacency.length} res=${p.resources.length}`);
    }
    $("previewOut").textContent = lines.filter(Boolean).join("\n");
  }

  async function refreshDropboxStatus() {
    const res = await bg("scrap/dropbox-status");
    if (!res.ok) {
      setText("dropboxStatus", res.error || "Status failed");
      return;
    }
    if (!res.connected) {
      setText(
        "dropboxStatus",
        `Not connected. Options redirect URI:\n${res.redirectUri}`
      );
      return;
    }
    setText(
      "dropboxStatus",
      `Connected as ${res.account?.email || "Dropbox user"} · path ${res.sitesPath}`
    );
  }

  async function refreshNativeStatus() {
    const res = await bg("scrap/native-status");
    if (res.available) {
      setText("nativeStatus", "Native host available.");
    } else {
      setText(
        "nativeStatus",
        `Native host not available (${res.error || "not installed"}). Phase 2 optional.`
      );
    }
  }

  async function saveSite() {
    $("saveOut").textContent = "Saving…";
    const repo = ScrapPresets.buildResourceRepository(
      $("rootFolder").value,
      $("presetId").value
    );
    const site = {
      name: $("name").value.trim(),
      rootUrl: $("rootUrl").value.trim(),
      urlPattern: $("urlPattern").value.trim(),
      adjacencyXPath: $("adjacencyXPath").value.trim(),
      resourceXPath: $("resourceXPath").value.trim(),
      resourceRepository: repo
    };
    const res = await bg("scrap/dropbox-save-site", { site });
    if (!res.ok) {
      $("saveOut").textContent = res.error || "Save failed";
      return;
    }
    $("saveOut").textContent = JSON.stringify(
      {
        path: res.path,
        rev: res.rev,
        siteCount: res.siteCount,
        retried: res.retried || false,
        site: res.site
      },
      null,
      2
    );
  }

  async function listSites() {
    $("saveOut").textContent = "Loading…";
    const res = await bg("scrap/dropbox-list-sites");
    if (!res.ok) {
      $("saveOut").textContent = res.error || "List failed";
      return;
    }
    $("saveOut").textContent = res.missing
      ? `No file at ${res.path} yet (will create on save).`
      : `Sites at ${res.path}:\n${(res.names || []).map((n) => `- ${n}`).join("\n") || "(empty)"}`;
  }

  async function scrapOp(op) {
    const name = $("name").value.trim();
    if (!name) {
      $("nativeOut").textContent = "Set a site name first.";
      return;
    }
    $("nativeOut").textContent = `Running ${op}…`;
    const payload =
      op === "traverse"
        ? { op: "traverse", siteName: name }
        : {
            op: "resources",
            siteName: name,
            pageUrl: $("rootUrl").value.trim() || undefined
          };
    const res = await bg("scrap/native-preview", { payload });
    if (!res.ok) {
      $("nativeOut").textContent = res.error || "Native call failed";
      return;
    }
    $("nativeOut").textContent = JSON.stringify(res.response, null, 2);
  }

  function fillPresets() {
    for (const p of ScrapPresets.PATH_FRAGMENT_PRESETS) {
      const opt = document.createElement("option");
      opt.value = p.id;
      opt.textContent = p.label;
      $("presetId").appendChild(opt);
    }
  }

  chrome.runtime.onMessage.addListener((msg) => {
    if (msg?.type === "scrap/pick-result") {
      applyPickToFields();
    }
  });

  $("useCurrentPage").addEventListener("click", () => useCurrentPage().catch(console.error));
  $("pickAdjacency").addEventListener("click", () => startPick("adjacency").catch(alert));
  $("pickResource").addEventListener("click", () => startPick("resource").catch(alert));
  $("stopPick").addEventListener("click", () =>
    sendToActiveTab({ type: "scrap/stop-pick" }).catch(alert)
  );
  $("highlightAdjacency").addEventListener("click", () => highlight("adjacency").catch(alert));
  $("highlightResource").addEventListener("click", () => highlight("resource").catch(alert));
  $("runPreview").addEventListener("click", () => runPreview().catch(alert));
  $("connectDropbox").addEventListener("click", async () => {
    const res = await bg("scrap/dropbox-connect");
    if (!res.ok) {
      alert(res.error || "Connect failed");
    }
    await refreshDropboxStatus();
  });
  $("refreshSites").addEventListener("click", () => listSites().catch(alert));
  $("saveSite").addEventListener("click", () => saveSite().catch(alert));
  $("scrapTraverse").addEventListener("click", () => scrapOp("traverse").catch(alert));
  $("scrapResources").addEventListener("click", () => scrapOp("resources").catch(alert));

  fillPresets();
  useCurrentPage().catch(() => {});
  refreshDropboxStatus().catch(() => setText("dropboxStatus", "Dropbox status unavailable"));
  refreshNativeStatus().catch(() => setText("nativeStatus", "Native status unavailable"));

  // Poll pick results while panel is open (content script messages SW; panel asks SW)
  setInterval(() => applyPickToFields().catch(() => {}), 800);
})();
