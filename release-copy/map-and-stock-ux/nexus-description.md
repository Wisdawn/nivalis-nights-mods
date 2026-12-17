# Map & Stock - UX Enhancements

Version 1.1.0.

Optional addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** in *Nivalis Nights*. It adds a layout-aware Ctrl+F fresh-search shortcut and click-to-clear for the Market search, and cleans up two visual annoyances in Map & Stock's own interface: header ornaments that overlap text, and nameless rows at the top of the Market table.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on Nivalis Nights Update #12, build 27285797, alongside [Map & Stock - Compatibility Patch](https://www.nexusmods.com/nivalisnights/mods/207) 1.1.0. A later game or Map & Stock update may need a new release.

## What it does

### Search (since 1.0.0)

- With Map & Stock open, **Ctrl+F** switches to Market if necessary, clears the query, refreshes the results and puts the cursor in the search box, without changing the category. By default the addon tries to use the key that types F on your active keyboard layout; if detection fails it falls back to physical F. You can also set a fixed key.
- **Left-clicking a populated search box** clears the query immediately and refreshes the results.
- **Both actions discard the current search text.** They are for starting over, not resuming an existing query. Each feature can be disabled independently.

### Visual fixes (new in 1.1.0)

- **Header bars without the overlapping gold ornament.** Map & Stock draws its header bars with a sliced game sprite whose angled gold end-caps crossed the **ITEM** column label and sort arrow on the Market tab, the **ROUTE** banner text and selected **vendor name** on the Trade Map tab, and the item-drawer header. This addon replaces those bars, in memory, with the same flat accent band that Map & Stock itself uses when its title sprite is missing. Header text, column alignment, sorting click areas, row alignment, route and vendor interactions are unchanged.
- **Nameless Market rows hidden.** The game ships a few item entries with an empty display name (four configured economy items that no vendor offers or buys, and one empty stub). Map & Stock lists them as nameless rows at the very top of the Market table, and its search cannot match them. This addon removes blank-named entries from the Market list before the table and its counters are built, so the chip counts, "Showing X of Y" summary and favorites stay consistent. If a future update gives those items names, they reappear automatically.

## Requirements

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** must be installed first. It is not included.
- **BepInEx 6 for Unity IL2CPP**, installed for the game. This addon is not for the Mono loader.

Can be installed together with **[Map & Stock - Compatibility Patch](https://www.nexusmods.com/nivalisnights/mods/207)**; they change different parts of Map & Stock. This is an optional UI addon, not a fix for Map & Stock loading crashes.

## Install

1. Install the requirements. If setting up BepInEx for the first time, follow its Unity IL2CPP instructions, launch the game once, then close it.
2. Create `BepInEx\plugins\MapAndStockUX\` inside the game's installation folder.
3. Put **`MapAndStockUX.dll`** in that folder and launch the game. If you used 1.0.0, replace the DLL; keep one copy only.

Use the release DLL; no source build is needed. Do not install `.pdb`, `.deps.json`, or game/BepInEx DLLs from a build folder.

## Use

Open Map & Stock using its own controls (F8 by default). From either tab, hold **Ctrl** and press the key that types **F**, then type a new query in Market. With the mouse, left-click a populated Market search box to clear it. The addon does not open a closed Map & Stock window and has no separate settings window.

## Settings

After the first launch, close the game, then open `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg` and restart the game after editing.

**Section `Search`:**

- `EnableFreshSearchShortcut` (default `true`): set to `false` to disable the fresh-search shortcut.
- `EnableClickToClear` (default `true`): set to `false` to stop clicks from clearing existing queries.
- `SearchKey` (default `Auto`): leave for layout detection, or set a physical key name such as `F` or `U` (paired with Ctrl).

**Section `Visual`:**

- `EnableHeaderLayoutFix` (default `true`): set to `false` to restore Map & Stock's original gold header ornament.
- `HideUnnamedItems` (default `true`): set to `false` to show the blank-named Market rows again.

Invalid key names fall back to `Auto` with a warning in the BepInEx log. Every module can be disabled independently without removing the DLL.

## Compatibility and help

- **Use one search addon at a time:** avoid combining with other addons that modify Map & Stock's search controls.
- **Shortcut not working?** Open Map & Stock first, check that the shortcut is enabled, and try `SearchKey = F` with a restart.
- **No effect?** Check that Map & Stock is installed and look in `BepInEx\LogOutput.log` for this addon's load message or a `did not patch` warning. Missing or renamed Map & Stock members can prevent a module from patching; other modules keep working.
- **Header looks plain or still overlaps:** the 1.1.0 change intentionally removes the gold ornament. Check the log for `HeaderLayoutFix flat title bar:` lines; set `EnableHeaderLayoutFix = false` to compare with the original.
- **Nameless rows still visible, or a row seems missing:** check the log for `UnnamedItemsFilter hid N nameless market entries`; set `HideUnnamedItems = false` to show them again. Only entries with an empty display name are affected.
- **Footer shows the wrong key?** With a manual override, the footer may still say `Ctrl+F`. Use your configured key instead.

## Changelog

### 1.1.0

- Replaced Map & Stock's overlapping gold header ornament with the parent's own flat accent-band style (Market header, item drawer, Trade Map route and vendor headers).
- Hid blank-named Market entries before table and counters are built (1007 -> 1002 items on the tested save); they return automatically if they receive names.
- Search features unchanged.

### 1.0.0

- Initial release: Ctrl + layout-aware search key for a fresh Market search; click-to-clear on a populated search box.

## Uninstall

Close the game and remove `MapAndStockUX.dll` from its plugin folder (and optionally `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg`). You can keep Map & Stock installed.

## Disclaimer

Unofficial community addon, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
