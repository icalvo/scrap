(function (global) {
  "use strict";

  const TOKEN_URL = "https://api.dropboxapi.com/oauth2/token";
  const AUTH_URL = "https://www.dropbox.com/oauth2/authorize";
  const API = "https://api.dropboxapi.com/2";
  const CONTENT = "https://content.dropboxapi.com/2";

  /** Same app key scrap uses; register the extension redirect URI in the Dropbox app console. */
  const DEFAULT_APP_KEY = "0lemimx20njvqt2";
  const DEFAULT_SITES_PATH = "/.scrap/sites.json";

  function base64Url(buffer) {
    const bytes = new Uint8Array(buffer);
    let str = "";
    for (const b of bytes) {
      str += String.fromCharCode(b);
    }
    return btoa(str).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
  }

  async function sha256(plain) {
    const data = new TextEncoder().encode(plain);
    return crypto.subtle.digest("SHA-256", data);
  }

  function randomVerifier() {
    const array = new Uint8Array(32);
    crypto.getRandomValues(array);
    return base64Url(array);
  }

  async function getSettings() {
    const stored = await chrome.storage.sync.get({
      dropboxAppKey: DEFAULT_APP_KEY,
      sitesPath: DEFAULT_SITES_PATH,
      refreshToken: "",
      accessToken: "",
      accessTokenExpiresAt: 0
    });
    return stored;
  }

  async function saveSettings(patch) {
    await chrome.storage.sync.set(patch);
  }

  async function ensureAccessToken() {
    const settings = await getSettings();
    if (
      settings.accessToken &&
      settings.accessTokenExpiresAt &&
      Date.now() < settings.accessTokenExpiresAt - 60_000
    ) {
      return settings.accessToken;
    }
    if (!settings.refreshToken) {
      throw new Error("Not connected to Dropbox. Connect in the extension options.");
    }
    const body = new URLSearchParams({
      grant_type: "refresh_token",
      refresh_token: settings.refreshToken,
      client_id: settings.dropboxAppKey || DEFAULT_APP_KEY
    });
    const res = await fetch(TOKEN_URL, {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body
    });
    if (!res.ok) {
      throw new Error(`Dropbox token refresh failed: ${res.status} ${await res.text()}`);
    }
    const json = await res.json();
    await saveSettings({
      accessToken: json.access_token,
      accessTokenExpiresAt: Date.now() + (json.expires_in || 14400) * 1000
    });
    return json.access_token;
  }

  async function connectWithPkce() {
    const settings = await getSettings();
    const appKey = settings.dropboxAppKey || DEFAULT_APP_KEY;
    const verifier = randomVerifier();
    const challenge = base64Url(await sha256(verifier));
    const redirectUri = chrome.identity.getRedirectURL();
    const authUrl = new URL(AUTH_URL);
    authUrl.searchParams.set("client_id", appKey);
    authUrl.searchParams.set("response_type", "code");
    authUrl.searchParams.set("token_access_type", "offline");
    authUrl.searchParams.set("code_challenge", challenge);
    authUrl.searchParams.set("code_challenge_method", "S256");
    authUrl.searchParams.set("redirect_uri", redirectUri);

    const redirect = await chrome.identity.launchWebAuthFlow({
      url: authUrl.toString(),
      interactive: true
    });
    const code = new URL(redirect).searchParams.get("code");
    if (!code) {
      throw new Error("Dropbox auth did not return a code");
    }

    const body = new URLSearchParams({
      code,
      grant_type: "authorization_code",
      client_id: appKey,
      redirect_uri: redirectUri,
      code_verifier: verifier
    });
    const res = await fetch(TOKEN_URL, {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body
    });
    if (!res.ok) {
      throw new Error(`Dropbox code exchange failed: ${res.status} ${await res.text()}`);
    }
    const json = await res.json();
    await saveSettings({
      refreshToken: json.refresh_token || settings.refreshToken,
      accessToken: json.access_token,
      accessTokenExpiresAt: Date.now() + (json.expires_in || 14400) * 1000
    });
    return { redirectUri, appKey };
  }

  async function disconnect() {
    await saveSettings({
      refreshToken: "",
      accessToken: "",
      accessTokenExpiresAt: 0
    });
  }

  async function downloadSites() {
    const settings = await getSettings();
    const token = await ensureAccessToken();
    const path = settings.sitesPath || DEFAULT_SITES_PATH;
    const res = await fetch(`${CONTENT}/files/download`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Dropbox-API-Arg": JSON.stringify({ path })
      }
    });
    if (!res.ok) {
      const bodyText = await res.text();
      let summary = bodyText;
      try {
        const err = JSON.parse(bodyText);
        summary = err.error_summary || JSON.stringify(err.error || err);
      } catch {
        /* keep raw */
      }
      if (
        res.status === 409 &&
        /not_found|path\/not_found/i.test(String(summary))
      ) {
        return { sites: [], rev: null, path, missing: true };
      }
      throw new Error(`Dropbox download failed: ${res.status} ${summary}`);
    }
    const apiResult = JSON.parse(res.headers.get("dropbox-api-result") || "{}");
    const text = await res.text();
    const sites = global.ScrapSites.parseSitesJson(text);
    return { sites, rev: apiResult.rev || null, path, missing: false };
  }

  async function uploadSites(sites, { rev } = {}) {
    const settings = await getSettings();
    const token = await ensureAccessToken();
    const path = settings.sitesPath || DEFAULT_SITES_PATH;
    const mode = rev
      ? { ".tag": "update", update: rev }
      : { ".tag": "overwrite" };
    const arg = {
      path,
      mode,
      mute: true,
      strict_conflict: Boolean(rev)
    };
    const body = JSON.stringify(sites, null, 2);
    const res = await fetch(`${CONTENT}/files/upload`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/octet-stream",
        "Dropbox-API-Arg": JSON.stringify(arg)
      },
      body
    });
    if (res.status === 409 && rev) {
      const conflict = new Error("Dropbox conflict: sites.json changed remotely. Reload and try again.");
      conflict.code = "conflict";
      throw conflict;
    }
    if (!res.ok) {
      throw new Error(`Dropbox upload failed: ${res.status} ${await res.text()}`);
    }
    return res.json();
  }

  /**
   * Download → upsert by name → upload with rev when available.
   */
  async function upsertSiteToDropbox(site) {
    const { sites, rev, path, missing } = await downloadSites();
    const next = global.ScrapSites.upsertSite(sites, site);
    try {
      const meta = await uploadSites(next, { rev: missing ? null : rev });
      return { path, rev: meta.rev, siteCount: next.length, site };
    } catch (err) {
      if (err.code === "conflict") {
        const again = await downloadSites();
        const merged = global.ScrapSites.upsertSite(again.sites, site);
        const meta = await uploadSites(merged, { rev: again.rev });
        return { path, rev: meta.rev, siteCount: merged.length, site, retried: true };
      }
      throw err;
    }
  }

  async function getAccount() {
    const token = await ensureAccessToken();
    const res = await fetch(`${API}/users/get_current_account`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json"
      },
      body: "null"
    });
    if (!res.ok) {
      throw new Error(`Dropbox account failed: ${res.status}`);
    }
    return res.json();
  }

  global.ScrapDropbox = {
    DEFAULT_APP_KEY,
    DEFAULT_SITES_PATH,
    getSettings,
    saveSettings,
    connectWithPkce,
    disconnect,
    downloadSites,
    uploadSites,
    upsertSiteToDropbox,
    getAccount,
    ensureAccessToken
  };
})(typeof globalThis !== "undefined" ? globalThis : window);
