/**
 * Build and rank scrap-compatible XPath candidates from a clicked element.
 * Prefer attribute leaves (a/@href, img/@src) for adjacency/resource pick modes.
 */
(function (global) {
  "use strict";

  function isElement(node) {
    return node && node.nodeType === Node.ELEMENT_NODE;
  }

  function attrLeaf(el, mode) {
    const tag = el.tagName?.toLowerCase();
    if (mode === "adjacency" || mode === "resource") {
      if (tag === "a" && el.hasAttribute("href")) {
        return "/@href";
      }
      if (tag === "img" && el.hasAttribute("src")) {
        return "/@src";
      }
    }
    if (mode === "resource" && el.hasAttribute("src")) {
      return "/@src";
    }
    if ((mode === "adjacency" || mode === "resource") && el.hasAttribute("href")) {
      return "/@href";
    }
    return "";
  }

  function nearestLinkOrMedia(el, mode) {
    let cur = el;
    while (isElement(cur)) {
      const tag = cur.tagName.toLowerCase();
      if (tag === "a" || tag === "img" || tag === "source" || tag === "video") {
        return cur;
      }
      if (mode === "resource" && (cur.hasAttribute("src") || cur.hasAttribute("href"))) {
        return cur;
      }
      cur = cur.parentElement;
    }
    return el;
  }

  function quote(value) {
    return String(value).replace(/'/g, "',\"'\",'");
  }

  function idPath(el, leaf) {
    if (!el.id) {
      return null;
    }
    return `//*[@id='${quote(el.id)}']${leaf}`;
  }

  function classPath(el, leaf) {
    const classes = [...el.classList].filter((c) => c && !/^(ng-|js-|is-|has-)/.test(c));
    if (classes.length === 0) {
      return null;
    }
    const tag = el.tagName.toLowerCase();
    const cls = classes
      .slice(0, 3)
      .map((c) => `contains(concat(' ', normalize-space(@class), ' '), ' ${c} ')`)
      .join(" and ");
    return `//${tag}[${cls}]${leaf}`;
  }

  function structuralPath(el, leaf) {
    const parts = [];
    let cur = el;
    while (isElement(cur) && cur !== document.documentElement) {
      const tag = cur.tagName.toLowerCase();
      if (cur.id) {
        parts.unshift(`*[@id='${quote(cur.id)}']`);
        break;
      }
      const parent = cur.parentElement;
      if (!parent) {
        parts.unshift(tag);
        break;
      }
      const siblings = [...parent.children].filter((c) => c.tagName === cur.tagName);
      if (siblings.length === 1) {
        parts.unshift(tag);
      } else {
        const index = siblings.indexOf(cur) + 1;
        parts.unshift(`${tag}[${index}]`);
      }
      cur = parent;
    }
    return `//${parts.join("/")}${leaf}`;
  }

  function dataAttrPath(el, leaf) {
    for (const attr of el.attributes ?? []) {
      if (attr.name.startsWith("data-") && attr.value && attr.value.length < 64) {
        const tag = el.tagName.toLowerCase();
        return `//${tag}[@${attr.name}='${quote(attr.value)}']${leaf}`;
      }
    }
    return null;
  }

  function evaluateXPath(xpath, context) {
    context = context || document;
    const result = [];
    try {
      const snap = context.evaluate(
        xpath,
        context,
        null,
        XPathResult.ORDERED_NODE_SNAPSHOT_TYPE,
        null
      );
      for (let i = 0; i < snap.snapshotLength; i++) {
        result.push(snap.snapshotItem(i));
      }
    } catch {
      return [];
    }
    return result;
  }

  function nodeToUrl(node, baseUrl) {
    baseUrl = baseUrl || location.href;
    let value = null;
    if (node?.nodeType === Node.ATTRIBUTE_NODE) {
      value = node.value;
    } else if (isElement(node)) {
      value = node.getAttribute("href") || node.getAttribute("src");
    } else if (typeof node === "string") {
      value = node;
    }
    if (!value) {
      return null;
    }
    try {
      return new URL(value, baseUrl).href;
    } catch {
      return null;
    }
  }

  function uniqueUrlsFromXPath(xpath, baseUrl) {
    const nodes = evaluateXPath(xpath);
    const urls = [];
    const seen = new Set();
    for (const node of nodes) {
      const url = nodeToUrl(node, baseUrl);
      if (url && !seen.has(url)) {
        seen.add(url);
        urls.push(url);
      }
    }
    return urls;
  }

  function scoreCandidate(xpath, preferredCount) {
    const matches = evaluateXPath(xpath);
    const count = matches.length;
    let score = 0;
    if (count === 0) {
      return { xpath, count, score: -1000 };
    }
    if (count === preferredCount) {
      score += 50;
    }
    if (count > 1 && count <= 40) {
      score += 20;
    }
    if (count === 1) {
      score += 5;
    }
    if (xpath.includes("@id")) {
      score += 30;
    }
    if (xpath.includes("@data-")) {
      score += 15;
    }
    if (xpath.includes("@class") || xpath.includes("contains(")) {
      score += 10;
    }
    if (/\[\d+\]/.test(xpath)) {
      score -= 15;
    }
    if (xpath.includes("/@href") || xpath.includes("/@src")) {
      score += 10;
    }
    return { xpath, count, score };
  }

  function proposeXPaths(clicked, mode) {
    mode = mode || "adjacency";
    const target = nearestLinkOrMedia(clicked, mode);
    const leaf = attrLeaf(target, mode);
    const preferred = evaluateXPath(structuralPath(target, leaf)).length;

    const raw = [
      idPath(target, leaf),
      dataAttrPath(target, leaf),
      classPath(target, leaf),
      structuralPath(target, leaf)
    ].filter(Boolean);

    const unique = [...new Set(raw)];
    return unique
      .map((xpath) => scoreCandidate(xpath, Math.max(preferred, 1)))
      .sort((a, b) => b.score - a.score);
  }

  function bestXPath(clicked, mode) {
    const ranked = proposeXPaths(clicked, mode);
    return ranked[0]?.xpath ?? null;
  }

  global.ScrapXPath = {
    evaluateXPath,
    nodeToUrl,
    uniqueUrlsFromXPath,
    proposeXPaths,
    bestXPath
  };
})(typeof globalThis !== "undefined" ? globalThis : window);
