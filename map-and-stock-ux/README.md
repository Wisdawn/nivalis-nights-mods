# Map & Stock - UX Enhancements

**Start a new Market search without switching tabs by hand.** This optional addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** in *Nivalis Nights* adds a fresh-search shortcut and click-to-clear. It also cleans up three header-text overlaps in Map & Stock's gold header decoration (see *Visual fix* below).

**The shortcut and click-to-clear erase the current search text.** Use them to start over, not to resume editing an existing query.

Version 1.1.0 adds the visual header fix; the search features are unchanged from 1.0.0. The visual fix is a candidate pending in-game verification (see *Visual fix*).

## Requirements and installation

- Install **Map & Stock** first; it is required, not included.
- Use **BepInEx 6 for Unity IL2CPP**, installed for the game. This is not a Mono plugin.

1. If BepInEx is not installed, follow its installation instructions for Unity IL2CPP, run the game once, then close it.
2. With the game closed, create `BepInEx\plugins\MapAndStockUX\` inside the game's installation folder.
3. Copy **`MapAndStockUX.dll`** into that folder, then launch the game. You do not need to build the source to use a release DLL.

Do not copy `.pdb`, `.deps.json`, or game/BepInEx DLLs from a build folder into your plugins folder.

## How to use

1. Open Map & Stock using its own controls. This addon does not open a closed Map & Stock window.
2. From either tab, hold **Ctrl** and press the key that types **F** on your active keyboard layout. With the default `SearchKey = Auto`, the addon tries to find that key; if it cannot, it falls back to the physical F key.
3. The addon switches to Market if needed, clears the query, refreshes the results and focuses search. Type your new query. The fresh-search chord does not cycle categories.
4. To discard a query with the mouse, left-click the populated Market search box. It clears immediately and refreshes the results.

Both features are enabled by default. If you want to edit existing queries by clicking in the box without losing them, disable `EnableClickToClear`.

## Visual fix: header bars and nameless market entries

Map & Stock 1.3.0 draws its header bars with the game's `9S_TitleFrame` sprite, sliced with very large side borders and no vertical borders. Its angled gold end-caps render wider than the short bars and cross the **ITEM** column label (and sort arrow) on the Market tab, the **ROUTE** banner text and the selected **vendor name** on the Trade Map tab, and the drawer header. A compact-cap variant fixed the text overlap but left the wide Market header background looking worse, so version 1.1.0 **removes the ornament**: every `Ui.TitleBar` image is turned into a flat accent band using the parent mod's own fallback style (plain white sprite, `Image.Type.Simple`, accent colour at 12% alpha). Label positions, column alignment, sort click areas, row alignment and map interactions are untouched, and nothing on disk is modified.

With `[Visual] HideUnnamedItems = true` (default), Market entries whose display name is blank are hidden in memory before the table and its counters are built. The game ships a few `ItemType` entries with an empty name (four real economy items with prices around 110k-132k that no vendor offers, plus one empty stub); Map & Stock otherwise shows them as nameless rows at the top of the list. Category and tag counts, the "Showing X of Y" summary and favourites stay consistent, and the filter re-runs on every data refresh.

Limitations:

- **Header appearance changed by design.** The gold ornament is gone on all four Map & Stock header bars; the flat band is subtler and matches the parent's own fallback. Set `EnableHeaderLayoutFix = false` to compare with the original ornament.
- If Map & Stock changes `Ui.TitleBar`, `Theme.Accent`, `Ui.White`, `Controller.Commodities`, `Commodity.Name` or `MarketTab.OnData`, the affected module logs `did not patch` and skips; search features are unaffected.
- Hidden nameless entries are identified only by blank `Name`; if a future game or Map & Stock update gives them names, they reappear normally (or set `HideUnnamedItems = false` to keep them visible).

## Configuration

After the first launch, close the game, then open BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg and edit the **[Search]** or **[Visual]** section. Restart the game to apply changes.

| Setting | Default | Effect |
|---|---|---|
| `EnableFreshSearchShortcut` | `true` | Enables Ctrl plus the search key for a new, blank search. |
| `EnableClickToClear` | `true` | Enables immediate clearing when you left-click a populated search box. |
| `SearchKey` | `Auto` | Tries to find the key that types F; falls back to physical F. Set a Unity Input System key name such as `F` or `U` for a physical-key override. Ctrl is still required. |
| `EnableHeaderLayoutFix` (section `[Visual]`) | `true` | Replaces Map & Stock's gold header ornament with a flat accent band (parent's own fallback style). Set `false` to restore the original ornaments. |
| `HideUnnamedItems` (section `[Visual]`) | `true` | Hides Market entries whose display name is blank. Set `false` to show the nameless rows again. |

Invalid key names fall back to `Auto` and produce a warning in the BepInEx log. Each module can be disabled independently without removing the DLL; set the search switches and both `[Visual]` switches to `false` to disable all patches.

## Compatibility and troubleshooting

- **Use one search addon at a time:** Market Search also changes Map & Stock's search, and using both together is untested.
- **Shortcut does nothing:** open Map & Stock first, check that `EnableFreshSearchShortcut` is `true`, and try `SearchKey = F` as a physical-key override. Restart after editing the config.
- **Clicking erases text you wanted to keep:** set `EnableClickToClear = false` and restart.
- **No search changes after installation:** confirm Map & Stock is installed and check the BepInEx log for this addon's load message or a `did not patch` warning. Renamed or missing Map & Stock members can prevent patching; this addon is not a loading-crash fix.
- **Header looks plain / still overlaps:** check the BepInEx log for `[HeaderLayoutFix] flat title bar:` lines (one per bar) or a `did not patch` warning. Set `EnableHeaderLayoutFix = false` to return to the original ornaments; this does not affect search.
- **Nameless rows still visible / missing rows:** check the log for `[UnnamedItemsFilter] hid N nameless market entries` (or `did not patch`). Set `HideUnnamedItems = false` to show them again.
- **Using a key override:** the Market footer may still say `Ctrl+F`; follow your configured key, not that hint.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on Nivalis Nights Update #12: the 1.0.0 search features. The 1.1.0 visual changes (flat header bands, hidden nameless entries) are built and startup-verified; final visual confirmation is recorded in the project's verification notes. A later game or Map & Stock update may need a new release.

## Uninstall

Close the game and remove `MapAndStockUX.dll` from its plugin folder. Leave Map & Stock installed if you still use it.

## Building and packaging

For source builds, copy the repository's `Directory.Build.props.example` to `Directory.Build.props` at the repository root and set `GameDir` to your game installation folder. With the .NET 6 SDK and the referenced game/BepInEx assemblies available, run `dotnet build -c Release` in `map-and-stock-ux`.

A player release archive should contain **`MapAndStockUX.dll` and the repository's `LICENSE` only**. Do not include `.pdb`, `.deps.json`, or game/BepInEx assemblies.

## Disclaimer

Unofficial community mod, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
