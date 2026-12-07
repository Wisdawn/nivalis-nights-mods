---
authored_by: tool-ux
completed_at: "2026-12-06T21:58:28.3326286Z"
authority_basis: "User-authorized documentation pilot, 2026-12-06; compatibility patch README rewrite"
---

# Map & Stock - Compatibility Patch

**A targeted runtime workaround for Map & Stock's `ObjectTag.get_HashCode()` error.** This companion plugin for *Nivalis Nights* is intended for the market-data loading problem associated with that error, not every cause of a loading hang.

**Requires [Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) and BepInEx 6 for Unity IL2CPP (Windows x64).** It does not replace Map & Stock or add search controls.

## Install

1. Install the game's [BepInEx 6](https://github.com/BepInEx/BepInEx) Unity IL2CPP loader if needed. Run the game once, then close it.
2. Install Map & Stock using its own instructions. Close the game before adding this patch.
3. Extract `MapAndStockCompatPatch.dll` from the release archive. Create `BepInEx\plugins\MapAndStockCompatPatch\` inside your game installation and put the DLL there.
4. Launch the game, load your game, and open Map & Stock as you normally would. There is no separate patch window or activation key.

The final plugin path should be `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll`, relative to the game's installation folder. Do not install a second copy in another plugins folder.

**Install only the patch DLL.** Keep the archive's `LICENSE` for reference. Do not copy `.pdb`, `.deps.json`, game DLLs or BepInEx DLLs from a build output into the plugins folder.

## What to expect

At startup, the patch inspects Map & Stock's assembly for the old `ObjectTag.get_HashCode()` reference in `GameData.TagsOf`. When needed, it redirects the `TagsOf` call inside `GameData.ItemInfo` to a replacement that uses tag `InstanceID` values. It patches code in memory rather than overwriting Map & Stock's DLL.

Check `BepInEx\LogOutput.log` if you need to confirm startup behavior:

- **Applied:** `Map & Stock Compat Patch 1.0.0 loaded (redirected ...` reports the number of redirected calls. This confirms patch application, not that every Map & Stock feature has been tested.
- **Not needed:** `compatibility patch not needed and skipped` means the inspection did not find the old reference. It is not a guarantee of compatibility with every future version.
- **Inspection failed:** `Could not inspect StockMarket.dll via Mono.Cecil; applying patch as fallback.` means the patch attempts to apply despite the failed check.
- **Skipped or ineffective:** `StockMarket.GameData not found`, `Expected StockMarket.GameData members not found`, or `no GameData.TagsOf call site was found` means the intended workaround could not be applied normally.

## If market data still does not load

Confirm that Map & Stock and the correct BepInEx loader are installed, check the DLL path above, and look for the startup messages in `BepInEx\LogOutput.log`. A different error or a change to Map & Stock may need a different fix. When reporting a problem, include your game, Map & Stock and BepInEx versions plus the relevant log excerpt; remove personal paths or other private information before sharing it.

## Remove or update

Close the game. To remove the workaround, delete only `MapAndStockCompatPatch.dll` from its plugin folder. To update, replace that DLL with the new release while the game is closed. Leave Map & Stock and BepInEx installed if you still use them.

## Build from source

For source users, install a .NET SDK that supports `net6.0`. In the repository root, copy `Directory.Build.props.example` to `Directory.Build.props` and set `GameDir` to your game installation. The BepInEx core and generated interop assemblies referenced by the project must exist there. Run `dotnet build -c Release` inside `map-and-stock-compat-patch`. This is not required when installing a release DLL.

## Release packaging

Include only `MapAndStockCompatPatch.dll` and the repository's `LICENSE` in the release archive. Do not include `.pdb`, `.deps.json`, or game/BepInEx DLLs. Archive contents must be checked before release.

## Disclaimer

Unofficial community mod. **Not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
