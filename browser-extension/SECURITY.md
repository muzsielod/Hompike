# Security model

## Intended capability

Hompike Browser Companion is a user-invoked decorative overlay. Its intended data inputs are limited to:

- window.innerWidth and window.innerHeight, to keep the overlay inside the visible viewport;
- PointerEvent.clientX and PointerEvent.clientY, to turn the dog's head and eyes toward the pointer.

It creates one overlay element and a closed Shadow DOM for its own presentation. It does not read page text, form controls, links, document title, page URL, cookies, storage, clipboard, or event targets. It does not intercept clicks.

## Browser permissions

The extension requests exactly activeTab and scripting. It does not request persistent host permissions or register always-on content scripts. The service worker injects the local companion.js file only in response to an extension-action click. A second click invokes cleanup and removes listeners, timers, animation frames, and the overlay.

Chrome documents activeTab as temporary access granted after a user gesture such as clicking the extension action. Access is revoked when the user navigates to a different origin or closes the tab. scripting is used with this temporary grant; no all_urls or other host permission is required.

## Explicit non-features

- No network connections, fetch/XHR/WebSocket/EventSource.
- No analytics, telemetry, crash reporting, account, or cloud service.
- No screenshot, screen recording, tab capture, camera, or microphone APIs.
- No form reading, clipboard access, cookie access, history, downloads, or browser-tab enumeration.
- No remote scripts, dynamic imports, eval, new Function, external fonts, images, or libraries.
- No local or synchronized storage.

## Threat model and limitations

This design reduces exposure but does not prove absolute security. The injected code executes in the browser renderer and can technically use DOM APIs; the browser permission model does not sandbox it down to pointer coordinates only. The source-code policy and CI checks are intended to keep its actual behaviour narrow. A compromised source repository, release account, browser, operating system, or build pipeline could still produce a malicious package. A hostile page or another extension may also interfere with the visible overlay.

On managed devices, installation must comply with company policy. Do not bypass enterprise browser controls, endpoint protection, or extension allowlists.

## Release review checklist

- Confirm manifest.json contains only activeTab and scripting permissions.
- Confirm no host_permissions, content_scripts, web_accessible_resources, or externally connectable entry exists.
- Inspect service-worker.js and companion.js for changes to data collection, network access, storage, or permissions.
- Verify the ZIP SHA-256 against the release metadata before installation.
