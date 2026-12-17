# Nivalis Nights Mods

Companion plugins for *Nivalis Nights*, using BepInEx's Unity IL2CPP loader.

## Mods
- **[map-and-stock-compat-patch](map-and-stock-compat-patch/)** - Restores Map & Stock compatibility on recent *Nivalis Nights* updates (Update #10+ `ObjectTag` fix and Update #12 `TimedStock` / `SupplyIcon` fixes). Independent modules skip themselves automatically when no longer needed.
- **[map-and-stock-ux](map-and-stock-ux/)** - Optional addon: draggable scrollbars on every Map & Stock list, calm hover-intent item preview cards (**hold Shift for instant preview**), layout-aware Ctrl+F fresh search, click-to-clear, flat header bands, and hidden blank-named Market rows.

See each mod's README for usage, configuration, troubleshooting and removal.

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — install it first.

1. Install [BepInEx 6](https://github.com/BepInEx/BepInEx) for Unity IL2CPP (Windows x64) following its instructions. Run the game once, then close it.
2. Copy only the mod DLL into its own folder: `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll` and/or `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll`. Do not copy .deps.json, .pdb, or any game or BepInEx DLL.
3. Launch the game.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on *Nivalis Nights* Update #12 (build 27285797). A later game or Map & Stock update may need a new release.

## Building Locally
See each mod's README for source-build instructions. Both projects target `net6.0` and need an SDK that supports it. Building is not required to install a release DLL.

When packaging a release archive, include `LICENSE` alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game or BepInEx DLL.

## Disclaimer
These are unofficial, community-made mods. They are **not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock (RNGKZK). Use at your own risk.

## License

Version 1.0.0 (git tag `v1.0.0`) was released under the MIT License and stays available under MIT, permanently, to everyone. From version 1.0.1 on, this code is licensed under the PolyForm Noncommercial License 1.0.0 with an additional permission for platform creator rewards and voluntary tips. See [LICENSE](LICENSE), and keep it with every copy, including release archives.
