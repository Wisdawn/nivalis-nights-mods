# Map & Stock - Compatibility Patch

Version 1.1.0.

## Summary

Restores Map & Stock compatibility with recent Nivalis Nights updates by fixing market-data loading failures and related breakage caused by removed or renamed game APIs. Includes the original ObjectTag workaround (Update #10+) and new Update #12 compatibility fixes for timed stock and supply icons. If your loading hang has another cause, this patch will not help.

## Requirements

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)**, installed first. This patch is a companion, not a replacement.
- **[BepInEx 6](https://github.com/BepInEx/BepInEx) for Unity IL2CPP, Windows x64**, set up for the game.

Tested in-game with Map & Stock 1.3.0, BepInEx 6.0.0-be.793 (Unity 2020.3.49f1), on Nivalis Nights Update #12, build 27285797, with [Map & Stock - UX Enhancements](https://www.nexusmods.com/nivalisnights/mods/208) 1.0.0 / 1.1.0 installed alongside: market data loads again, with prices, price history charts, best buy and best sell, filters, favorites, Trade Map vendor markers, vendor inventory and route generation. Older game builds are not tested with 1.1.0. A later game or Map & Stock update may need a new release.

Can be installed together with **[Map & Stock - UX Enhancements](https://www.nexusmods.com/nivalisnights/mods/208)**; they change different parts of Map & Stock.

## Install and use

1. If BepInEx is not installed, set up its Unity IL2CPP loader, run the game once, then close it. Install Map & Stock using its own instructions.
2. With the game closed, extract `MapAndStockCompatPatch.dll` into `BepInEx\plugins\MapAndStockCompatPatch\` inside your game installation. Create that folder if needed. If you used version 1.0.0, replace that DLL; keep one copy only.
3. Launch the game, load a save, and open Map & Stock as usual. The patch runs at startup; there is no separate patch window, activation key or added search control.

The final path is `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll`.

## What it changes

In memory only; Map & Stock's files are not changed. Three independent modules each activate only when Map & Stock still calls the removed game member and the running game no longer provides it; each skips itself when no longer needed.

- **ObjectTag (Update #10+):** replaces Map & Stock's broken tag lookup with one that uses `ObjectTag.InstanceID`.
- **TimedStock (Update #12):** fixes the market-data initialization failure caused by the removed `TimedStock.GetPriceModifier`. Event labels show `Shortage · N d left` / `Surplus · N d left` without a percentage; actual prices still come from the game.
- **SupplyIcon (newer builds):** collects the shortage/surplus icons from `MorningReportWindow`, the successor of the removed `SupplyTrendWindow`.

Known limitations: no percentage is shown for market events; the residual half-effect on the day after an event ends is not shown; supply icons require a `MorningReportWindow` to be loaded when the overlay is first built.

## Check startup or troubleshoot

Look in `BepInEx\LogOutput.log`:

- `Map & Stock Compat Patch 1.1.0 loaded: ObjectTag=..., TimedStock=..., SupplyIcon=...` summarizes the three modules.
- Per-module lines ending in `APPLIED` (for example `TimedStock APPLIED (replaced 2 ApplyTimedStock call site(s) ...)`) confirm the redirects were installed. This does not by itself prove every Map & Stock feature works.
- `NOT_NEEDED (...)` means the parent mod or game no longer needs that module; `UNSUPPORTED (...)` / `FAILED (...)` include the reason. `Could not inspect StockMarket.dll with Mono.Cecil` means the parent checks were unavailable and no module was forced on.
- Advanced switches: `BepInEx\config\wisdawn.nivalis.mapandstock.compat.cfg`, section `Modules`: `EnableObjectTagFix`, `EnableTimedStockFix`, `EnableSupplyIconFix` (default all `true`).

If market data still does not load, check the requirements and install path, then inspect the log for other errors. When reporting a problem, include the game, Map & Stock and BepInEx versions and the relevant log excerpt. Remove personal paths and other private information before sharing logs.

## Changelog

### 1.1.0

- Added compatibility with the revised timed-stock and market-event systems in Nivalis Nights Update #12.
- Fixed market initialization failing because `TimedStock.GetPriceModifier` is no longer available. Event labels show `Shortage · N d left` / `Surplus · N d left` without a price percentage.
- Added supply/surplus icon recovery from `MorningReportWindow` (successor of the removed `SupplyTrendWindow`), when a window is available at overlay build time.
- Retained the original ObjectTag compatibility workaround (Update #10+).
- Each workaround now runs independently and skips itself when no longer needed.
- Improved startup diagnostics (per-module status and a summary line).
- Added advanced per-module switches in `BepInEx\config\wisdawn.nivalis.mapandstock.compat.cfg` for troubleshooting.

### 1.0.0

- Initial release: ObjectTag compatibility workaround for Update #10+.

## Uninstall or update

Close the game. To remove, delete the `BepInEx\plugins\MapAndStockCompatPatch\` folder (and optionally `BepInEx\config\wisdawn.nivalis.mapandstock.compat.cfg`). To update, replace the DLL. Leave Map & Stock and BepInEx installed if you still use them.

## Disclaimer

Unofficial community mod. Not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
