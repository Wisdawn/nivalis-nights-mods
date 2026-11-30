# Map & Stock — UX Enhancements

Optional standalone BepInEx 6 (Unity IL2CPP) UX addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** by RNGKZK.

- `Ctrl+F` opens a fresh, blank Market search from either tab without cycling categories.
- Layout-aware by default (`SearchKey = Auto` automatically detects whichever key types `F` on QWERTY, Workman, Dvorak, Colemak, AZERTY, etc., with manual override supported).
- Clicking a populated search box clears it immediately.
- Configurable in `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg` (`EnableFreshSearchShortcut`, `EnableClickToClear`, `SearchKey`).

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — this addon does nothing without it. Install Map & Stock first.

1. Install [BepInEx 6](https://github.com/BepInEx/BepInEx) for the game if you have not already (run the game once, then close it).
2. Copy **only `MapAndStockUX.dll`** into `BepInEx\plugins\MapAndStockUX\`.
3. Launch the game.

Do **not** copy `MapAndStockUX.deps.json`, `MapAndStockUX.pdb`, or any game/BepInEx DLL — those are already provided by the game and BepInEx.

Tested with Map & Stock 1.3.0, BepInEx 6.0.0-be.793, and Unity 2020.3.49f1.

## Packaging
Ship `LICENSE` in the release archive alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game/BepInEx DLL.

## Disclaimer
Unofficial community mod. **Not affiliated with or endorsed by** the developers of *Nivalis Nights* or Map & Stock (RNGKZK). Use at your own risk.
