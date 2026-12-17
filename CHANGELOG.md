# Changelog

## Map & Stock - Compatibility Patch

### 1.1.0 (2026-12-17)

- Added compatibility with the revised timed-stock and market-event systems in Nivalis Nights Update #12 (build 27285797).
- Fixed market initialization failing because `TimedStock.GetPriceModifier(Int32)` is no longer available. Event labels show `Shortage · N d left` / `Surplus · N d left` without a price percentage (the new severity value is not a price multiplier).
- Added supply/surplus icon recovery from `MorningReportWindow` (successor of the removed `SupplyTrendWindow`), used when a window is loaded at overlay build time.
- Retained the original ObjectTag compatibility workaround (Update #10+).
- Split the plugin into three independent, separately gated modules (ObjectTag, TimedStock, SupplyIcon). Each activates only when Map & Stock still references the removed game member and the running game no longer provides it; no module's result can skip another.
- Added per-module startup diagnostics (`APPLIED` / `NOT_NEEDED` / `UNSUPPORTED` / `FAILED (reason)` plus a summary line) and advanced switches in `BepInEx\config\wisdawn.nivalis.mapandstock.compat.cfg`.
- Tested in-game with Map & Stock 1.3.0, BepInEx 6.0.0-be.793 (Unity 2020.3.49f1), Update #12 build 27285797, alongside Map & Stock - UX Enhancements 1.0.0 / 1.1.0. Known limitations: no percentage on event labels; day-after residual effect not shown; icons depend on a loaded `MorningReportWindow`; older game builds untested.

### 1.0.0 (2026-11-30)

- Initial release: runtime workaround for Map & Stock's `ObjectTag.get_HashCode()` failure on Update #10+ (redirects `GameData.ItemInfo`'s `TagsOf` call to `ObjectTag.InstanceID`).

## Map & Stock - UX Enhancements

### 1.1.0 (2026-12-17)

- Visual fix: Map & Stock's gold header ornament (the sliced `9S_TitleFrame` sprite whose angled end-caps overlapped the Market ITEM label, the Trade Map ROUTE/vendor-name headers and the item drawer header) is replaced in memory with the parent mod's own flat accent-band fallback style. Label positions, column alignment, sorting hit areas and map/vendor interactions are untouched. Config: `[Visual] EnableHeaderLayoutFix`.
- Visual fix: Market entries with a blank display name (game `ItemType` entries with an empty `Name`: four real economy items with no vendor offers plus one zero-value stub) are hidden in memory before the table and counts are built. Config: `[Visual] HideUnnamedItems`.
- Existing Ctrl + layout-aware search key and click-to-clear features are unchanged.

### 1.0.0 (2026-11-30)

- Initial release: Ctrl + layout-aware search key ("F") for a fresh Market search, click-to-clear on a populated search box.
