/* global importScripts, ScrapDropbox, ScrapSites, ScrapPresets */

importScripts(
  chrome.runtime.getURL("lib/sites.js"),
  chrome.runtime.getURL("lib/presets.js"),
  chrome.runtime.getURL("lib/dropbox.js")
);

const NATIVE_HOST = "com.icalvo.scrap.extension";

chrome.sidePanel?.setPanelBehavior?.({ openPanelOnActionClick: true }).catch(() => {});

chrome.runtime.onMessage.addListener((msg, sender, sendResponse) => {
  handleMessage(msg, sender)
    .then(sendResponse)
    .catch((err) => sendResponse({ ok: false, error: String(err.message || err) }));
  return true;
});

async function handleMessage(msg, sender) {
  switch (msg?.type) {
    case "scrap/pick-result":
      await chrome.storage.session.set({ lastPick: msg });
      return { ok: true };

    case "scrap/get-last-pick": {
      const { lastPick } = await chrome.storage.session.get("lastPick");
      return { ok: true, lastPick: lastPick || null };
    }

    case "scrap/dropbox-connect": {
      const info = await ScrapDropbox.connectWithPkce();
      return { ok: true, ...info };
    }

    case "scrap/dropbox-disconnect":
      await ScrapDropbox.disconnect();
      return { ok: true };

    case "scrap/dropbox-status": {
      const settings = await ScrapDropbox.getSettings();
      let account = null;
      if (settings.refreshToken) {
        try {
          account = await ScrapDropbox.getAccount();
        } catch {
          account = null;
        }
      }
      return {
        ok: true,
        connected: Boolean(settings.refreshToken),
        sitesPath: settings.sitesPath,
        appKey: settings.dropboxAppKey,
        redirectUri: chrome.identity.getRedirectURL(),
        account: account
          ? { email: account.email, name: account.name?.display_name }
          : null
      };
    }

    case "scrap/dropbox-list-sites": {
      const { sites, rev, path, missing } = await ScrapDropbox.downloadSites();
      return {
        ok: true,
        path,
        rev,
        missing,
        names: ScrapSites.siteNames(sites),
        sites
      };
    }

    case "scrap/dropbox-save-site": {
      const site = ScrapSites.buildSiteDraft(msg.site || {});
      const errors = ScrapSites.validateScrappable(site);
      if (errors.length) {
        return { ok: false, error: errors.join("; "), errors };
      }
      const result = await ScrapDropbox.upsertSiteToDropbox(site);
      return { ok: true, ...result };
    }

    case "scrap/presets":
      return { ok: true, presets: ScrapPresets.PATH_FRAGMENT_PRESETS };

    case "scrap/build-repo":
      return {
        ok: true,
        resourceRepository: ScrapPresets.buildResourceRepository(
          msg.rootFolder,
          msg.presetId
        )
      };

    case "scrap/native-preview": {
      const response = await sendNative(msg.payload);
      return { ok: true, response };
    }

    case "scrap/native-status": {
      try {
        const response = await sendNative({ op: "ping" });
        return { ok: true, available: true, response };
      } catch (err) {
        return { ok: true, available: false, error: String(err.message || err) };
      }
    }

    case "scrap/forward-to-tab": {
      const tabId = msg.tabId || sender.tab?.id;
      if (!tabId) {
        const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
        if (!tab?.id) {
          throw new Error("No active tab");
        }
        return chrome.tabs.sendMessage(tab.id, msg.message);
      }
      return chrome.tabs.sendMessage(tabId, msg.message);
    }

    default:
      return { ok: false, error: `Unknown message type: ${msg?.type}` };
  }
}

function sendNative(payload) {
  return new Promise((resolve, reject) => {
    try {
      chrome.runtime.sendNativeMessage(NATIVE_HOST, payload, (response) => {
        if (chrome.runtime.lastError) {
          reject(new Error(chrome.runtime.lastError.message));
          return;
        }
        resolve(response);
      });
    } catch (err) {
      reject(err);
    }
  });
}
