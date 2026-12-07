# Nivalis Nights Mods

Companion plugins for *Nivalis Nights*, using BepInEx's Unity IL2CPP loader.

## Mods
- **[map-and-stock-compat-patch](map-and-stock-compat-patch/)** — Targeted runtime workaround for Map & Stock's `ObjectTag.get_HashCode()` error, not every loading hang. Skips patching when inspection finds no old reference; if inspection fails, it attempts the patch as a fallback.
- **[map-and-stock-ux](map-and-stock-ux/)** — Optional fresh-search shortcut and click-to-clear for Map & Stock. Both clear the existing query; the shortcut's key is configurable and paired with Ctrl.

See each mod's README for usage, configuration, troubleshooting and removal.

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — install it first.

1. Install [BepInEx](https://github.com/BepInEx/BepInEx) for Unity IL2CPP using its installation instructions. Run the game once, then close it before adding plugins.
2. Copy **only the mod DLL** into its own folder under `BepInEx\plugins\<mod>\`, i.e. `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll` and/or `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll`. Do **not** copy `deps.json`, `.pdb`, or any game/BepInEx DLL — those are already provided by the game and BepInEx.
3. Launch the game.

When packaging a release archive, include `LICENSE` alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game or BepInEx DLL.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1). A later game or Map & Stock update may need a new release.

## Building Locally
See each mod's README for source-build instructions. Both projects target `net6.0` and need an SDK that supports it. Building is not required to install a release DLL.

## Disclaimer
These are unofficial, community-made mods. They are **not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock (RNGKZK). Use at your own risk.

## License
MIT. See [LICENSE](LICENSE) for the full license and copyright notice. Preserve that file when packaging a release.
