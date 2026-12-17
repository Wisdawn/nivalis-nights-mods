# Map & Stock - Compatibility Patch

**A runtime compatibility layer for [Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) on recent Nivalis Nights updates.** It restores Map & Stock features that break when the game removes or renames APIs the mod calls, without modifying or redistributing the original DLL.

**Requires Map & Stock and BepInEx 6 for Unity IL2CPP (Windows x64).** It is a companion, not a replacement, and adds no search controls (see Map & Stock - UX Enhancements for those).

Version 1.1.0. Startup-verified with Map & Stock 1.3.0, BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on Nivalis Nights Update #12, build 27285797. In-game verification status for this release is recorded in the project's verification notes; a later game or Map & Stock update may need a new release.

## What it fixes

Each fix is an independent module that runs only when **both** the installed Map & Stock still calls the removed game member **and** the running game no longer provides it. When Map & Stock fixes a problem upstream, the matching module skips itself automatically.

| Module | Game change | What the patch does |
|---|---|---|
| **ObjectTag** (Update #10+) | `ObjectTag.get_HashCode()` removed | Redirects `GameData.ItemInfo`'s `TagsOf` call to a replacement using `ObjectTag.InstanceID` (the original 1.0.0 fix). |
| **TimedStock** (Update #12) | `TimedStock.GetPriceModifier(int)` removed; shortage/surplus pricing reworked to ramp gradually | Redirects the two `ApplyTimedStock` calls in Map & Stock's commodity iterator to a replacement that keeps the original `Shortage · N d left` / `Surplus · N d left` event labels **without a price percentage**. Prices themselves come from the game and are untouched. |
| **SupplyIcon** (newer builds) | `SupplyTrendWindow` no longer exists; `MorningReportWindow` has the same `shortageImage` / `abundanceImage` | Redirects `Theme.Harvest`'s `HarvestSupply` call to a replacement that reads those two sprites from `MorningReportWindow` when one is loaded. |

Code is patched in memory only; `StockMarket.dll` on disk is never modified.

### Known limitations

- Event labels do not show a percentage. Update #12's `GetSeverity` value is not a direct replacement for the old price multiplier, so none is fabricated.
- The half-strength effect on the day after a shortage/surplus ends is not represented in the label; the label disappears after `lastDay` as it did before. That state is not passed into the code path the patch replaces.
- Supply/surplus icons require a `MorningReportWindow` to exist when the overlay is first built; if none is loaded they simply stay empty. Icons are unrelated to vendor markers.
- These checks are capability-based and not a promise of compatibility with every future release.

## Install

1. If BepInEx is not installed, set up its Unity IL2CPP loader, run the game once, then close it. Install Map & Stock using its own instructions.
2. With the game closed, extract `MapAndStockCompatPatch.dll` into `BepInEx\plugins\MapAndStockCompatPatch\` inside your game installation. Create that folder if needed. **Replace the old DLL** if you had 1.0.0; do not keep two copies.
3. Launch the game and load a save. The patch runs at startup; there is no separate window, activation key or added control.

The final path is `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll`. Install only the patch DLL; keep the archive's `LICENSE` for reference. Do not copy `.pdb`, `.deps.json`, game DLLs or BepInEx DLLs into the plugins folder.

## Check startup or troubleshoot

Look in `BepInEx\LogOutput.log`:

- `Map & Stock Compat Patch 1.1.0 loaded: ObjectTag=..., TimedStock=..., SupplyIcon=...` - one summary line with each module's state.
- Per-module lines: `[ObjectTag] APPLIED (...)`, `[TimedStock] APPLIED (replaced 2 ApplyTimedStock call site(s) ...)`, `[SupplyIcon] APPLIED (replaced 1 HarvestSupply call site(s) ...)` confirm the in-memory redirects were installed. `NOT_NEEDED (...)` means the parent mod or game no longer needs that module. `UNSUPPORTED (...)` / `FAILED (...)` include the reason.
- If `Could not inspect StockMarket.dll with Mono.Cecil` appears, the parent-side checks were unavailable and each module reports `UNSUPPORTED` instead of guessing.
- If market data still does not load, check the requirements and install path, then look for other errors in the log. When reporting a problem, include game, Map & Stock and BepInEx versions plus the relevant log excerpt; remove personal paths and private information before sharing.

### Module switches (advanced)

`BepInEx\config\wisdawn.nivalis.mapandstock.compat.cfg` has `[Modules] EnableObjectTagFix`, `EnableTimedStockFix`, `EnableSupplyIconFix` (default `true`). They exist for isolation testing and troubleshooting; normal users should leave them on.

## Remove or update

Close the game. To remove, delete the `BepInEx\plugins\MapAndStockCompatPatch\` folder (or just the DLL) and optionally the config file. To update, replace the DLL while the game is closed. Leave Map & Stock and BepInEx installed if you still use them.

## Build from source

Install a .NET SDK that supports `net6.0`. In the repository root, copy `Directory.Build.props.example` to `Directory.Build.props` and set `GameDir` to your game installation; the BepInEx core and generated interop assemblies must exist there. Run `dotnet build -c Release` inside `map-and-stock-compat-patch`. The project references `StockMarket.dll` at compile time only (`Private=false`) for the `Commodity` type name; it is not copied to the output and the built assembly does not reference the parent mod.

## Release packaging

Include only `MapAndStockCompatPatch.dll` (under `BepInEx/plugins/MapAndStockCompatPatch/`) and the repository's `LICENSE` in the release archive. Do not include `.pdb`, `.deps.json`, or game/BepInEx DLLs. Check archive contents before release.

## Disclaimer

Unofficial community mod. **Not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
