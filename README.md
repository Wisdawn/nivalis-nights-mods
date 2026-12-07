---
authored_by: UNKNOWN
completed_at: UNKNOWN
authority_basis: "User-directed shared-root README correction under the upload pilot S1 and S2"
revision_record:
  - edited_by: tool-ux
    edited_at: "2026-12-06T22:02:54.0190003Z"
    scope: "Source-qualified feature and dependency summaries; remove unsupported version assertions; link unchanged license instead of duplicating attribution"
---

# Nivalis Nights Mods

Companion plugins for *Nivalis Nights*, using BepInEx's Unity IL2CPP loader (sources: `map-and-stock-compat-patch/Plugin.cs:8,15-18`; `map-and-stock-ux/Plugin.cs:6,14-17`).

## Mods
- **[map-and-stock-compat-patch](map-and-stock-compat-patch/)** — Targeted runtime workaround for Map & Stock's `ObjectTag.get_HashCode()` error, not every loading hang. Skips patching when inspection finds no old reference; if inspection fails, it attempts the patch as a fallback (source: `map-and-stock-compat-patch/Plugin.cs:35-61,64-91`).
- **[map-and-stock-ux](map-and-stock-ux/)** — Optional fresh-search shortcut and click-to-clear for Map & Stock. Both clear the existing query; the shortcut's key is configurable and paired with Ctrl (source: `map-and-stock-ux/Plugin.cs:27-43`).

See each mod's README for usage, configuration, troubleshooting and removal.

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — install it first (sources: `map-and-stock-compat-patch/Plugin.cs:16`; `map-and-stock-ux/Plugin.cs:15`).

1. Install [BepInEx](https://github.com/BepInEx/BepInEx) for Unity IL2CPP using its installation instructions (loader references: `map-and-stock-compat-patch/MapAndStockCompatPatch.csproj:12-18`; `map-and-stock-ux/MapAndStockUX.csproj:12-18`). Run the game once, then close it before adding plugins.
2. Copy **only the mod DLL** into its own folder under `BepInEx\plugins\<mod>\`, i.e. `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll` and/or `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll`. Do **not** copy `deps.json`, `.pdb`, or any game/BepInEx DLL — those are already provided by the game and BepInEx.
3. Launch the game.

When packaging a release archive, include `LICENSE` alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game or BepInEx DLL.

**Compatibility: UNVERIFIED.** No exact tested game, Map & Stock, BepInEx or Unity version combination is established here. An upstream update may require a new plugin release; the source references above establish implementation dependencies, not runtime test results.

## Building Locally
See each mod's README for source-build instructions. Both projects target `net6.0` and need an SDK that supports it (sources: `map-and-stock-compat-patch/MapAndStockCompatPatch.csproj:3`; `map-and-stock-ux/MapAndStockUX.csproj:3`). Building is not required to install a release DLL.

## Disclaimer
These are unofficial, community-made mods. They are **not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock (RNGKZK). Use at your own risk.

## License
MIT. See [LICENSE](LICENSE) for the full license and copyright notice. Preserve that file when packaging a release.
