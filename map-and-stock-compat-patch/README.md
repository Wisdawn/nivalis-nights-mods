# Map & Stock — Compatibility Patch

Standalone runtime BepInEx 6 (Unity IL2CPP) fix for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** by RNGKZK.

Fixes `MissingMethodException: Nivalis.InventorySystem.ObjectTag.get_HashCode()` (infinite "Loading market data…" hang on Update #10+) by redirecting `StockMarket.GameData.ItemInfo`'s `TagsOf` call to `ObjectTag.InstanceID` in memory.

- Modifies or redistributes zero Map & Stock files.
- Inspects `StockMarket.dll` on startup via `Mono.Cecil` and automatically skips patching if a future update fixes the call upstream.

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — this patch does nothing without it. Install Map & Stock first.

1. Install [BepInEx 6](https://github.com/BepInEx/BepInEx) for the game if you have not already (run the game once, then close it).
2. Copy **only `MapAndStockCompatPatch.dll`** into `BepInEx\plugins\MapAndStockCompatPatch\`.
3. Launch the game.

Do **not** copy `MapAndStockCompatPatch.deps.json`, `MapAndStockCompatPatch.pdb`, or any game/BepInEx DLL — those are already provided by the game and BepInEx.

Tested with Map & Stock 1.3.0, BepInEx 6.0.0-be.793, and Unity 2020.3.49f1.

## Packaging
Ship `LICENSE` in the release archive alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game/BepInEx DLL.

## Disclaimer
Unofficial community mod. **Not affiliated with or endorsed by** the developers of *Nivalis Nights* or Map & Stock (RNGKZK). Use at your own risk.
