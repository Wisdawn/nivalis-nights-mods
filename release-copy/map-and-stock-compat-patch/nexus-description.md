---
authored_by: tool-ux
completed_at: "2026-12-06T21:58:28.3326286Z"
authority_basis: "User-authorized documentation pilot, 2026-12-06; compatibility patch release description"
---

# Map & Stock - Compatibility Patch

## Summary

A targeted runtime workaround for Map & Stock's `ObjectTag.get_HashCode()` error in *Nivalis Nights*. Intended for the market-data loading problem associated with that error, not every cause of a loading hang.

## Requirements

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)**, installed first. This patch is a companion, not a replacement.
- **[BepInEx 6](https://github.com/BepInEx/BepInEx) for Unity IL2CPP, Windows x64**, set up for the game.

## Install and use

1. If BepInEx is not installed, set up its Unity IL2CPP loader, run the game once, then close it. Install Map & Stock using its own instructions.
2. With the game closed, extract `MapAndStockCompatPatch.dll` into `BepInEx\plugins\MapAndStockCompatPatch\` inside your game installation. Create that folder if needed.
3. Launch the game, load your game, and open Map & Stock as usual. The patch runs at startup; there is no separate patch window, activation key or added search control.

The final path is `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll`, relative to the game installation. Install only one copy. Keep the included `LICENSE` for reference; do not install `.pdb`, `.deps.json`, game DLLs or BepInEx DLLs from build output.

## What it changes

The patch redirects Map & Stock's `GameData.ItemInfo` call to `TagsOf` to a replacement that uses tag `InstanceID` values. The change is applied in memory; it does not overwrite Map & Stock's DLL.

At startup, it checks Map & Stock's assembly for the old `ObjectTag.get_HashCode()` reference in `GameData.TagsOf`. If that reference is absent, it skips the patch. If the inspection fails, it attempts to apply the patch as a fallback. This check is not a promise of compatibility with every future release.

## Check startup or troubleshoot

Look in `BepInEx\LogOutput.log` for these messages:

- `Map & Stock Compat Patch 1.0.0 loaded (redirected ...` confirms that calls were redirected. It does not establish that all Map & Stock behavior is working.
- `compatibility patch not needed and skipped` means the old reference was not found during inspection.
- `Could not inspect StockMarket.dll via Mono.Cecil; applying patch as fallback.` means inspection failed and patching is attempted anyway.
- `StockMarket.GameData not found`, `Expected StockMarket.GameData members not found`, or `no GameData.TagsOf call site was found` indicates the workaround could not be applied normally.

If market data still does not load, check the requirements and install path, then inspect the log for other errors. When reporting a problem, include the game, Map & Stock and BepInEx versions and the relevant log excerpt. Remove personal paths and other private information before sharing logs.

## Uninstall or update

Close the game. Delete only `MapAndStockCompatPatch.dll` from its plugin folder to remove this workaround, or replace it with a new release to update. Leave Map & Stock and BepInEx installed if you still use them.

## Disclaimer

Unofficial community mod. Not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
