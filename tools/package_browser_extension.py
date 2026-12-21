#!/usr/bin/env python3
"""Validate the narrow Hompike MV3 manifest and create a self-contained ZIP."""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
EXT = ROOT / "browser-extension"
REQUIRED_FILES = (
    "manifest.json",
    "service-worker.js",
    "companion.js",
    "README.md",
    "SECURITY.md",
)
FORBIDDEN_JS_PATTERNS = {
    "network fetch": r"\bfetch\s*\(",
    "XMLHttpRequest": r"\bXMLHttpRequest\b",
    "WebSocket": r"\bWebSocket\b",
    "EventSource": r"\bEventSource\b",
    "extension storage": r"\bchrome\.storage\b|\bbrowser\.storage\b",
    "web storage": r"\blocalStorage\b|\bsessionStorage\b",
    "cookie access": r"\bdocument\.cookie\b",
    "clipboard access": r"\bnavigator\.clipboard\b",
    "tab or screen capture": r"\bcaptureVisibleTab\b|\bgetDisplayMedia\b|\bgetUserMedia\b",
    "dynamic code execution": r"\beval\s*\(|\bnew\s+Function\b|\bimport\s*\(",
}
FORBIDDEN_PAGE_READS = {
    "page HTML extraction": r"\binnerHTML\b|\bouterHTML\b",
    "DOM selector/query": r"\bquerySelector(?:All)?\s*\(|\bgetElementById\s*\(|\bgetElementsBy\w+\s*\(",
    "page text or URL access": r"\bdocument\.(?:title|URL|documentURI|referrer)\b",
    "event target/path inspection": r"\.target\b|\.composedPath\s*\(",
    "form field access": r"\bHTMLInputElement\b|\bHTMLTextAreaElement\b|\bHTMLSelectElement\b|\b\.value\b",
}


def fail(message: str) -> None:
    print(f"ERROR: {message}", file=sys.stderr)
    raise SystemExit(1)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()

    for relative in REQUIRED_FILES:
        if not (EXT / relative).is_file():
            fail(f"required file is missing: browser-extension/{relative}")

    try:
        manifest = json.loads((EXT / "manifest.json").read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        fail(f"manifest.json is invalid: {exc}")

    if manifest.get("manifest_version") != 3:
        fail("Manifest V3 is required")
    if set(manifest.get("permissions", [])) != {"activeTab", "scripting"} or len(manifest.get("permissions", [])) != 2:
        fail("permissions must be exactly activeTab and scripting")

    prohibited_manifest_keys = {
        "host_permissions", "optional_permissions", "optional_host_permissions",
        "content_scripts", "web_accessible_resources", "externally_connectable",
        "oauth2", "content_security_policy", "declarative_net_request",
    }
    present = prohibited_manifest_keys.intersection(manifest)
    if present:
        fail("prohibited manifest keys found: " + ", ".join(sorted(present)))

    if manifest.get("background", {}).get("service_worker") != "service-worker.js":
        fail("unexpected service worker entry point")
    if manifest.get("action", {}).get("default_title") != "Show or hide Hompike":
        fail("unexpected action configuration")

    source_files = [EXT / "service-worker.js", EXT / "companion.js"]
    for path in source_files:
        source = path.read_text(encoding="utf-8")
        for label, pattern in FORBIDDEN_JS_PATTERNS.items():
            if re.search(pattern, source, flags=re.IGNORECASE):
                fail(f"{label} API/pattern found in {path.name}")

    companion = (EXT / "companion.js").read_text(encoding="utf-8")
    for label, pattern in FORBIDDEN_PAGE_READS.items():
        if re.search(pattern, companion, flags=re.IGNORECASE):
            fail(f"{label} API/pattern found in companion.js")
    for required in ("pointermove", "event.clientX", "event.clientY", "window.innerWidth", "window.innerHeight"):
        if required not in companion:
            fail(f"expected pointer/viewport input missing: {required}")

    worker = (EXT / "service-worker.js").read_text(encoding="utf-8")
    if "chrome.scripting.executeScript" not in worker or 'files: ["companion.js"]' not in worker:
        fail("service worker must inject only the packaged companion.js file")
    if "chrome.tabs" in worker:
        fail("tabs API is not permitted")

    output = args.output.resolve()
    output.parent.mkdir(parents=True, exist_ok=True)
    # Fixed timestamps and sorted paths make identical source trees package
    # deterministically, simplifying independent SHA-256 verification.
    fixed_time = (2026, 12, 21, 0, 0, 0)
    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for relative in sorted(REQUIRED_FILES):
            source = EXT / relative
            info = zipfile.ZipInfo(relative, date_time=fixed_time)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = (0o100644 & 0xFFFF) << 16
            archive.writestr(info, source.read_bytes())

    digest = hashlib.sha256(output.read_bytes()).hexdigest()
    print("Validated Manifest V3 permissions: activeTab, scripting")
    print(f"Validated {len(REQUIRED_FILES)} packaged files; no prohibited APIs/patterns detected")
    print(f"Package: {output}")
    print(f"SHA-256: {digest}")


if __name__ == "__main__":
    main()
