# Map & Stock — Compatibility Patch

Standalone runtime BepInEx 6 (Unity IL2CPP) fix for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** by RNGKZK.

Fixes `MissingMethodException: Nivalis.InventorySystem.ObjectTag.get_HashCode()` (infinite "Loading market data…" hang on Update #10+) by redirecting `StockMarket.GameData.ItemInfo`'s `TagsOf` call to `ObjectTag.InstanceID` in memory.

- Modifies or redistributes zero Map & Stock files.
- Inspects `StockMarket.dll` on startup via `Mono.Cecil` and automatically skips patching if a future update fixes the call upstream.
