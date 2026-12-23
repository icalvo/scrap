(function (global) {
  "use strict";

  /**
   * Merge rules for scrap sites.json (array of site objects).
   * Upsert by site name; preserve other sites and unknown fields on the matched site when patching.
   */
  function parseSitesJson(text) {
    if (!text || !String(text).trim()) {
      return [];
    }
    const parsed = JSON.parse(text);
    if (!Array.isArray(parsed)) {
      throw new Error("sites.json must be a JSON array of site definitions");
    }
    return parsed;
  }

  function upsertSite(sites, site) {
    if (!site || !site.name) {
      throw new Error("Site must have a name");
    }
    const next = Array.isArray(sites) ? [...sites] : [];
    const index = next.findIndex((s) => s && s.name === site.name);
    if (index >= 0) {
      next[index] = { ...next[index], ...site };
    } else {
      next.push(site);
    }
    return next;
  }

  function removeSite(sites, name) {
    return (sites || []).filter((s) => s?.name !== name);
  }

  function siteNames(sites) {
    return (sites || []).map((s) => s?.name).filter(Boolean);
  }

  function suggestUrlPattern(rootUrl) {
    try {
      return new URL(rootUrl).hostname;
    } catch {
      return "";
    }
  }

  function buildSiteDraft(fields) {
    const site = {
      name: fields.name,
      rootUrl: fields.rootUrl || undefined,
      urlPattern: fields.urlPattern || undefined,
      adjacencyXPath: fields.adjacencyXPath || undefined,
      resourceXPath: fields.resourceXPath || undefined,
      resourceType: fields.resourceType || "downloadLink",
      resourceRepository: fields.resourceRepository
    };
    Object.keys(site).forEach((key) => {
      if (site[key] === undefined || site[key] === "") {
        delete site[key];
      }
    });
    return site;
  }

  function validateScrappable(site) {
    const errors = [];
    if (!site?.name) {
      errors.push("name is required");
    }
    if (!site?.resourceXPath) {
      errors.push("resourceXPath is required");
    }
    if (!site?.resourceRepository) {
      errors.push("resourceRepository is required");
    } else {
      if (site.resourceRepository.type !== "filesystem") {
        errors.push("resourceRepository.type must be filesystem");
      }
      if (!site.resourceRepository.rootFolder) {
        errors.push("resourceRepository.rootFolder is required");
      }
      if (
        !Array.isArray(site.resourceRepository.pathFragments) ||
        site.resourceRepository.pathFragments.length === 0
      ) {
        errors.push("resourceRepository.pathFragments is required");
      }
    }
    return errors;
  }

  global.ScrapSites = {
    parseSitesJson,
    upsertSite,
    removeSite,
    siteNames,
    suggestUrlPattern,
    buildSiteDraft,
    validateScrappable
  };
})(typeof globalThis !== "undefined" ? globalThis : window);
