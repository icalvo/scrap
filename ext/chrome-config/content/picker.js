(function () {
  "use strict";

  const HIGHLIGHT_CLASS = "scrap-ext-highlight";
  const HOVER_CLASS = "scrap-ext-hover";
  let active = false;
  let mode = "adjacency";
  let styleEl = null;

  function ensureStyle() {
    if (styleEl) {
      return;
    }
    styleEl = document.createElement("style");
    styleEl.textContent = `
      .${HIGHLIGHT_CLASS} { outline: 2px solid #e85d04 !important; outline-offset: 2px !important; background: rgba(232,93,4,0.15) !important; }
      .${HOVER_CLASS} { outline: 2px dashed #219ebc !important; outline-offset: 2px !important; cursor: crosshair !important; }
      html.scrap-ext-picking, html.scrap-ext-picking * { cursor: crosshair !important; }
    `;
    document.documentElement.appendChild(styleEl);
  }

  function clearHighlights() {
    document.querySelectorAll(`.${HIGHLIGHT_CLASS}, .${HOVER_CLASS}`).forEach((el) => {
      el.classList.remove(HIGHLIGHT_CLASS, HOVER_CLASS);
    });
  }

  function elementFromNode(node) {
    if (!node) {
      return null;
    }
    if (node.nodeType === Node.ATTRIBUTE_NODE) {
      return node.ownerElement;
    }
    if (node.nodeType === Node.ELEMENT_NODE) {
      return node;
    }
    return node.parentElement;
  }

  function highlightXPath(xpath) {
    clearHighlights();
    const nodes = ScrapXPath.evaluateXPath(xpath);
    for (const node of nodes) {
      const el = elementFromNode(node);
      if (el) {
        el.classList.add(HIGHLIGHT_CLASS);
      }
    }
    return {
      matchCount: nodes.length,
      urls: ScrapXPath.uniqueUrlsFromXPath(xpath)
    };
  }

  function onMove(ev) {
    if (!active) {
      return;
    }
    document.querySelectorAll(`.${HOVER_CLASS}`).forEach((el) => el.classList.remove(HOVER_CLASS));
    const el = document.elementFromPoint(ev.clientX, ev.clientY);
    if (el) {
      el.classList.add(HOVER_CLASS);
    }
  }

  function onClick(ev) {
    if (!active) {
      return;
    }
    ev.preventDefault();
    ev.stopPropagation();
    const el = document.elementFromPoint(ev.clientX, ev.clientY);
    if (!el) {
      return;
    }
    const ranked = ScrapXPath.proposeXPaths(el, mode);
    const best = ranked[0]?.xpath || null;
    const preview = best ? highlightXPath(best) : { matchCount: 0, urls: [] };
    chrome.runtime.sendMessage({
      type: "scrap/pick-result",
      mode,
      xpath: best,
      candidates: ranked.slice(0, 5),
      matchCount: preview.matchCount,
      urls: preview.urls.slice(0, 50),
      pageUrl: location.href
    });
  }

  function start(pickMode) {
    ensureStyle();
    mode = pickMode || "adjacency";
    active = true;
    document.documentElement.classList.add("scrap-ext-picking");
    document.addEventListener("mousemove", onMove, true);
    document.addEventListener("click", onClick, true);
  }

  function stop() {
    active = false;
    document.documentElement.classList.remove("scrap-ext-picking");
    document.removeEventListener("mousemove", onMove, true);
    document.removeEventListener("click", onClick, true);
    document.querySelectorAll(`.${HOVER_CLASS}`).forEach((el) => el.classList.remove(HOVER_CLASS));
  }

  chrome.runtime.onMessage.addListener((msg, _sender, sendResponse) => {
    if (msg?.type === "scrap/start-pick") {
      start(msg.mode);
      sendResponse({ ok: true });
      return true;
    }
    if (msg?.type === "scrap/stop-pick") {
      stop();
      sendResponse({ ok: true });
      return true;
    }
    if (msg?.type === "scrap/highlight-xpath") {
      ensureStyle();
      const preview = highlightXPath(msg.xpath || "");
      sendResponse({ ok: true, ...preview });
      return true;
    }
    if (msg?.type === "scrap/clear-highlights") {
      clearHighlights();
      sendResponse({ ok: true });
      return true;
    }
    if (msg?.type === "scrap/page-info") {
      sendResponse({
        ok: true,
        pageUrl: location.href,
        title: document.title,
        hostname: location.hostname
      });
      return true;
    }
    return false;
  });

  globalThis.ScrapPicker = { start, stop, highlightXPath, clearHighlights };
})();
