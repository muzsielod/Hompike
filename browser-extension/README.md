# Hompike Browser Companion

A small Manifest V3 extension for Chromium browsers, including Google Chrome and Microsoft Edge. It adds a tiny animated dachshund to the currently active webpage only after the user clicks the extension toolbar button.

## Use

- Click the Hompike toolbar icon to show the dachshund on the current tab.
- Click the icon again to remove it.
- The dog wanders along the bottom of the visible page, pauses occasionally, turns its head and eyes toward the pointer, and flicks its tongue from time to time.
- It does not intercept clicks or block page interaction because the overlay uses pointer-events: none.

The extension cannot run on browser-internal pages or certain protected pages, such as chrome:// pages and the browser's extension store.

## Install locally

1. Extract the ZIP to a folder that you control.
2. Open chrome://extensions in Chrome or edge://extensions in Edge.
3. Enable Developer mode.
4. Choose Load unpacked and select the extracted browser-extension folder.
5. Pin Hompike to the toolbar, then click it on a normal webpage.

On a managed company workstation, follow your organisation's extension-installation policy and ask IT before enabling developer mode or loading an unpacked extension.

## Permissions and privacy

The manifest requests exactly two permissions:

- activeTab: temporary permission for the active tab after the user invokes the extension action.
- scripting: allows the service worker to inject the local companion script into that temporarily authorised tab.

It declares no host_permissions, content_scripts, tabs, storage, webRequest, cookies, downloads, clipboardRead, clipboardWrite, nativeMessaging, or debugger permissions.

The extension includes no network requests, analytics, telemetry, remote code, external fonts, external images, or third-party runtime libraries. It stores no data.

The injected script attaches a closed Shadow DOM overlay and uses viewport dimensions plus only PointerEvent.clientX and PointerEvent.clientY to position the dog's gaze. It does not inspect event targets, page text, links, form fields, cookies, URLs, or page content. The overlay has pointer-events: none, so it does not intercept clicks.

Security limitation: an extension that injects an overlay into a webpage necessarily runs code in the page renderer and has technical access to the DOM APIs available to injected scripts. The browser does not enforce our promise to use only pointer coordinates; that restriction is enforced by the extension's source code and review/build checks. No browser extension can be described as absolutely or completely security-proof. Review the source and use only a release you trust.

## Build and verification

There is no compilation step, framework, package manager, or runtime dependency. The GitHub Actions workflow validates the manifest permission allowlist, checks for prohibited data/network APIs and packages only the extension files. The packaged ZIP can be inspected before installation.

See SECURITY.md for the security model and review checklist.
