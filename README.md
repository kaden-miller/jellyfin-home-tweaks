# Home Tweaks

Our own Jellyfin plugin. It adds the scripts and styles in [`tweaks/`](tweaks) to the
Jellyfin web interface, which is also what the LG TV app shows.

Works on Jellyfin 12 and Jellyfin 10.11. Nothing on the server's disk is modified:
the tweaks are added to the page as it is served, so server updates don't undo them
and uninstalling the plugin removes everything.

## Current tweaks

| File | What it does |
| --- | --- |
| `tweaks/tv-sign-out.js` | On the LG TV, Sign Out goes to the profile picker instead of the "enter server" screen. |

## Adding or changing a tweak

1. Add or edit a `.js` or `.css` file in `tweaks/`. Every file in that folder is included, in alphabetical order.
2. Commit, then release a new version (below).

Notes for TV tweaks:

- Older LG TVs run old browsers. Write plain old-style JavaScript (`var`, `function`), as in `tv-sign-out.js`.
- Each `.js` file runs in its own `<script>` tag, so a mistake in one does not stop the others.
- To limit a tweak to the TV, check `/web0s/i.test(navigator.userAgent)`.

## Releasing a new version

```sh
git tag v1.0.1
git push origin main v1.0.1
```

GitHub then builds the plugin, publishes it as a release, and adds it to
`manifest.json`. The Jellyfin server picks it up from there.

## Installing on the Jellyfin server (once)

1. **Dashboard → Plugins → Catalog → ⚙️ → ➕** and add this repository URL:
   ```
   https://raw.githubusercontent.com/kaden-miller/jellyfin-home-tweaks/main/manifest.json
   ```
2. In the **Catalog**, install **Home Tweaks**.
3. Restart the Jellyfin container.

## Getting updates onto the server

Jellyfin checks for plugin updates on its own schedule, or install the new version
from **Dashboard → Plugins**. Either way the new version only takes effect after the
Jellyfin container restarts. Then fully close and reopen the app on the TV.

## Building locally

```sh
./build.sh 1.0.1.0
```

Needs either the .NET 10 SDK or Docker. Produces two zips in `dist/`, one per
Jellyfin version.

## Layout

| Path | Purpose |
| --- | --- |
| `tweaks/` | The scripts and styles. This is the folder you will normally edit. |
| `Jellyfin.Plugin.HomeTweaks/` | The plugin itself (C#). Rarely needs touching. |
| `manifest.json` | The catalog file Jellyfin reads. Maintained by the release workflow. |
| `build.sh`, `scripts/`, `.github/` | Build and release tooling. |
