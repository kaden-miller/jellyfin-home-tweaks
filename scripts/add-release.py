#!/usr/bin/env python3
"""Adds a built release to manifest.json, the file a Jellyfin server reads to
find and update this plugin.

    python3 scripts/add-release.py 1.2.3.0 --repo owner/name

Expects ./build.sh to have produced the two zips in dist/ first.
"""
import argparse
import hashlib
import json
import pathlib
from datetime import datetime, timezone

GUID = "343acffb-60eb-494b-b6ed-ad1a1d7b62d8"  # must match Plugin.cs
NAME = "Home Tweaks"
ROOT = pathlib.Path(__file__).resolve().parent.parent

# Newest server line first: when two builds share a version number, a server
# takes the first one in the list that it is able to run.
TARGETS = [
    ("jf12", "12.0.0.0", "Jellyfin 12"),
    ("jf10", "10.11.0.0", "Jellyfin 10.11"),
]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("version", help="four numbers, e.g. 1.2.3.0")
    parser.add_argument("--repo", required=True, help="GitHub owner/name")
    parser.add_argument("--changelog", default="")
    parser.add_argument("--download-base", help="override where the zips are downloaded from (for testing)")
    args = parser.parse_args()

    parts = args.version.split(".")
    if len(parts) != 4 or not all(p.isdigit() for p in parts):
        parser.error("version must be four numbers, e.g. 1.2.3.0")
    tag = "v" + ".".join(parts[:3])
    base = args.download_base or f"https://github.com/{args.repo}/releases/download/{tag}"

    manifest_path = ROOT / "manifest.json"
    manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else []
    plugin = next((p for p in manifest if p.get("guid") == GUID), None)
    if plugin is None:
        plugin = {"guid": GUID, "versions": []}
        manifest.append(plugin)
    plugin.update({
        "name": NAME,
        "overview": "Our own tweaks to the Jellyfin web interface.",
        "description": "Adds the scripts and styles from this repo's tweaks folder to the Jellyfin web interface.",
        "owner": args.repo.split("/")[0],
        "category": "General",
    })

    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    entries = []
    for target, abi, label in TARGETS:
        zip_name = f"home-tweaks_{args.version}_{target}.zip"
        data = (ROOT / "dist" / zip_name).read_bytes()
        entries.append({
            "version": args.version,
            "changelog": (args.changelog or f"Release {tag}") + f" (build for {label})",
            "targetAbi": abi,
            "sourceUrl": f"{base}/{zip_name}",
            "checksum": hashlib.md5(data).hexdigest(),
            "timestamp": stamp,
        })

    # Re-running for the same version replaces it instead of duplicating it.
    older = [v for v in plugin["versions"] if v.get("version") != args.version]
    plugin["versions"] = entries + older

    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n")
    print(f"manifest.json: added {args.version} ({len(entries)} builds), {len(older)} older entries kept")


if __name__ == "__main__":
    main()
