(function () {
  "use strict";

  function urlsFromDoc(doc, xpath, baseUrl) {
    const result = [];
    const seen = new Set();
    try {
      const snap = doc.evaluate(
        xpath,
        doc,
        null,
        XPathResult.ORDERED_NODE_SNAPSHOT_TYPE,
        null
      );
      for (let i = 0; i < snap.snapshotLength; i++) {
        const node = snap.snapshotItem(i);
        const url = ScrapXPath.nodeToUrl(node, baseUrl);
        if (url && !seen.has(url)) {
          seen.add(url);
          result.push(url);
        }
      }
    } catch {
      return [];
    }
    return result;
  }

  /**
   * In-page BFS preview using adjacency + resource XPaths.
   * Same-origin only; capped depth/pages.
   */
  async function runInPagePreview({
    rootUrl,
    adjacencyXPath,
    resourceXPath,
    maxDepth = 3,
    maxPages = 50
  }) {
    const start = rootUrl || location.href;
    const origin = new URL(start).origin;
    const queue = [{ url: start, depth: 0 }];
    const visited = new Set();
    const pages = [];
    const allResources = new Set();

    while (queue.length > 0 && pages.length < maxPages) {
      const { url, depth } = queue.shift();
      if (visited.has(url)) {
        continue;
      }
      visited.add(url);

      let doc;
      let finalUrl = url;
      try {
        const current = location.href.split("#")[0];
        if (url.split("#")[0] === current) {
          doc = document;
          finalUrl = location.href;
        } else {
          const u = new URL(url);
          if (u.origin !== origin) {
            pages.push({
              url,
              depth,
              skipped: true,
              reason: "cross-origin",
              adjacency: [],
              resources: []
            });
            continue;
          }
          const res = await fetch(url, { credentials: "include" });
          if (!res.ok) {
            pages.push({
              url,
              depth,
              error: `HTTP ${res.status}`,
              adjacency: [],
              resources: []
            });
            continue;
          }
          finalUrl = res.url || url;
          const html = await res.text();
          doc = new DOMParser().parseFromString(html, "text/html");
        }
      } catch (err) {
        pages.push({
          url,
          depth,
          error: String(err.message || err),
          adjacency: [],
          resources: []
        });
        continue;
      }

      const adjUrls = adjacencyXPath ? urlsFromDoc(doc, adjacencyXPath, finalUrl) : [];
      const resUrls = resourceXPath ? urlsFromDoc(doc, resourceXPath, finalUrl) : [];

      for (const r of resUrls) {
        allResources.add(r);
      }

      pages.push({
        url: finalUrl,
        depth,
        adjacency: adjUrls,
        resources: resUrls
      });

      if (adjacencyXPath && depth < maxDepth) {
        for (const next of adjUrls) {
          try {
            if (new URL(next).origin !== origin) {
              continue;
            }
          } catch {
            continue;
          }
          if (!visited.has(next)) {
            queue.push({ url: next, depth: depth + 1 });
          }
        }
      }
    }

    return {
      pageCount: pages.length,
      resourceCount: allResources.size,
      resources: [...allResources],
      pages
    };
  }

  chrome.runtime.onMessage.addListener((msg, _sender, sendResponse) => {
    if (msg?.type === "scrap/in-page-preview") {
      runInPagePreview(msg)
        .then((result) => sendResponse({ ok: true, result }))
        .catch((err) => sendResponse({ ok: false, error: String(err.message || err) }));
      return true;
    }
    return false;
  });

  globalThis.ScrapPreview = { runInPagePreview };
})();
