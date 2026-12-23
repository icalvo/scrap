(function () {
  "use strict";

  const $ = (id) => document.getElementById(id);

  async function load() {
    const settings = await ScrapDropbox.getSettings();
    $("dropboxAppKey").value = settings.dropboxAppKey || ScrapDropbox.DEFAULT_APP_KEY;
    $("sitesPath").value = settings.sitesPath || ScrapDropbox.DEFAULT_SITES_PATH;
    $("redirectUri").textContent = chrome.identity.getRedirectURL();
    await refreshStatus();
    await pingNative();
  }

  async function refreshStatus() {
    const res = await chrome.runtime.sendMessage({ type: "scrap/dropbox-status" });
    if (!res.ok) {
      $("status").textContent = res.error || "Error";
      return;
    }
    $("status").textContent = res.connected
      ? `Connected as ${res.account?.email || "user"}`
      : "Not connected";
  }

  async function pingNative() {
    const res = await chrome.runtime.sendMessage({ type: "scrap/native-status" });
    $("nativeStatus").textContent = res.available
      ? "Host reachable"
      : `Not installed: ${res.error || ""}`;
    $("nativeOut").textContent = res.response
      ? JSON.stringify(res.response, null, 2)
      : "";
  }

  $("save").addEventListener("click", async () => {
    await ScrapDropbox.saveSettings({
      dropboxAppKey: $("dropboxAppKey").value.trim(),
      sitesPath: $("sitesPath").value.trim()
    });
    $("status").textContent = "Saved.";
  });

  $("connect").addEventListener("click", async () => {
    await ScrapDropbox.saveSettings({
      dropboxAppKey: $("dropboxAppKey").value.trim(),
      sitesPath: $("sitesPath").value.trim()
    });
    const res = await chrome.runtime.sendMessage({ type: "scrap/dropbox-connect" });
    $("status").textContent = res.ok ? "Connected." : res.error || "Failed";
    await refreshStatus();
  });

  $("disconnect").addEventListener("click", async () => {
    await chrome.runtime.sendMessage({ type: "scrap/dropbox-disconnect" });
    await refreshStatus();
  });

  $("pingNative").addEventListener("click", () => pingNative());

  load().catch((err) => {
    $("status").textContent = String(err.message || err);
  });
})();
