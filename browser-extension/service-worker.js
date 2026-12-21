"use strict";

// The action click is the only entry point. activeTab grants temporary access
// to the current tab for this user gesture; no host-wide access is requested.
chrome.action.onClicked.addListener((tab) => {
  if (!Number.isInteger(tab.id)) {
    return;
  }

  chrome.scripting.executeScript({
    target: { tabId: tab.id },
    files: ["companion.js"]
  }).then(() => {
    return chrome.action.setBadgeText({ tabId: tab.id, text: "" });
  }).catch(() => {
    // Browser-internal pages and some protected pages reject injection.
    // Show a local toolbar hint only; do not log or transmit page details.
    return chrome.action.setBadgeText({ tabId: tab.id, text: "!" })
      .then(() => chrome.action.setBadgeBackgroundColor({ tabId: tab.id, color: "#8b3a3a" }))
      .then(() => chrome.action.setTitle({
        tabId: tab.id,
        title: "Hompike cannot run on this protected browser page"
      }))
      .catch(() => undefined);
  });
});
