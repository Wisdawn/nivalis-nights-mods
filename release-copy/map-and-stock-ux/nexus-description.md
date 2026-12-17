# Map & Stock - UX Enhancements

Version 1.2.0 — optional quality-of-life addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** in *Nivalis Nights*.

**Quick tip (new in 1.2.0):** Hold **Shift** while pointing at any item to open its **hover preview card** (tooltip) **instantly**, bypassing the short hover delay.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on Nivalis Nights Update #12 (build 27285797), alongside **[Map & Stock - Compatibility Patch](https://www.nexusmods.com/nivalisnights/mods/207)** 1.1.0.

## What it does

### Navigation and hover cards (new in 1.2.0)

- **Calm item hover cards (hold Shift for instant preview):** Hover preview cards now wait briefly (~350 ms) while your cursor rests on a row instead of popping up over every row you sweep past. They hide immediately while scrolling or dragging a scrollbar, and stay out of the way briefly when you click a row to open its vendor drawer. **Hold Shift** anytime to show the card immediately (configurable to `Alt` or `None`).
- **Draggable rounded scrollbars on every list:** Adds a draggable scrollbar to the Market table, Item Vendor Drawer, and both Trade Map lists. Drag the thumb or click the track to jump; the bar hides automatically when a list fits on screen, stays clear of `MAP` and `%` columns, and blocks accidental row clicks while dragging.

### Visual cleanup (since 1.1.0)

- **Clean flat header bands:** Replaces Map & Stock's overlapping gold header ornaments (Market `ITEM`, Trade Map `ROUTE`/vendor headers, item drawer header) with the parent mod's own flat accent band. Text positions, sorting, and map interactions are untouched.
- **Nameless Market rows hidden:** Removes blank-named game item entries in memory before table rows and counts are built (1007 -> 1002 on tested saves). If a future game update names them, they reappear automatically.

### Search (since 1.0.0)

- **Ctrl+F fresh search:** From either tab, switches to Market, clears the query, refreshes results, and focuses the search box (layout-aware by default).
- **Click-to-clear:** Left-clicking a populated search box clears it immediately.
- *Both actions erase the current query* — they are for starting over, not resuming an edit.

## Requirements

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** installed first (required, not included).
- **BepInEx 6 for Unity IL2CPP** (Windows x64). Not for Mono.

Works alongside **[Map & Stock - Compatibility Patch](https://www.nexusmods.com/nivalisnights/mods/207)** (they change different parts of Map & Stock). This is a UI addon, not a crash fix.

## Install or update

1. Close the game.
2. Extract **`MapAndStockUX.dll`** into `BepInEx\plugins\MapAndStockUX\` inside your game folder (replace any older DLL; keep one copy only).
3. Launch the game and open Map & Stock (`F8`). No separate window is added.

Do not copy `.pdb`, `.deps.json`, or game/BepInEx DLLs.

## Settings

After first launch, close the game and edit `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg`, then relaunch. Every feature can be toggled independently.

**Section `Tooltip`:**

- `EnableSmartTooltip` (default `true`): master toggle for hover delay, scroll-hide, and instant preview key.
- `HoverDelayMs` (default `350`): milliseconds to rest on a row before the hover card opens (`0`–`2000`; `0` disables delay).
- `HideWhileScrolling` (default `true`): hides hover cards while scrolling, dragging a scrollbar, or right after a click.
- `InstantPreviewKey` (default `Shift`): hold for instant hover cards (`Shift`, `Alt`, or `None`).

**Section `Visual`:**

- `EnableScrollbar` (default `true`): draggable rounded scrollbar on all scrollable lists.
- `EnableHeaderLayoutFix` (default `true`): flat accent header bands (`false` restores original gold ornaments).
- `HideUnnamedItems` (default `true`): hides blank-named Market rows (`false` shows them again).

**Section `Search`:**

- `EnableFreshSearchShortcut` (default `true`): `Ctrl` + search key starts a fresh Market search.
- `EnableClickToClear` (default `true`): left-clicking a populated search box clears it.
- `SearchKey` (default `Auto`): layout-aware `F`, or a Unity key name such as `F` or `U` (paired with `Ctrl`).

## Compatibility and help

- **Use one search addon at a time:** avoid combining with other addons that modify Map & Stock's search controls.
- **No effect or partial effect?** Check `BepInEx\LogOutput.log` for the `Map & Stock UX Enhancements 1.2.0 loaded (...)` line or a `did not patch` warning. If a future Map & Stock update renames a member, only that module skips itself.
- **Footer shows `Ctrl+F` with a custom key?** Follow your configured key; the footer hint stays `Ctrl+F`.

## Changelog

### 1.2.0

- **Tip: hold Shift for instant item hover cards.** Added hover-intent delay (~350 ms), immediate hide-on-scroll/drag, and brief post-click suppression so hover cards stay out of your way until you want them.
- Added draggable rounded scrollbars to all four Map & Stock lists (Market table, Item Vendor Drawer, and Trade Map lists) with track-jump, auto-hide when not overflowing, and click-through protection.
- Existing search and 1.1.0 visual fixes unchanged.

### 1.1.0

- Replaced overlapping gold header ornaments with flat accent bands.
- Hid blank-named Market entries before table and counters are built.

### 1.0.0

- Initial release: layout-aware `Ctrl+F` fresh search and click-to-clear.

## Uninstall

Close the game and delete `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll` (and optionally `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg`).

## Disclaimer

Unofficial community addon, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
