# Map & Stock - UX Enhancements

Optional quality-of-life addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** in *Nivalis Nights* (version 1.2.0).

> **Quick tip:** Hold **`Shift`** while hovering any item to show its preview card (tooltip) **instantly**, bypassing the short hover delay.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1) on *Nivalis Nights* Update #12 (build 27285797), alongside [Map & Stock - Compatibility Patch](../map-and-stock-compat-patch/) 1.1.0.

## What it adds

- **Calm item hover cards + `Shift` instant preview (1.2.0):** Item preview cards wait ~350 ms while your cursor rests on a row, hide immediately while scrolling or dragging a scrollbar, and step aside briefly after a click so the vendor drawer opens cleanly. **Hold `Shift`** anytime for instant preview (configurable to `Alt` or `None`).
- **Draggable rounded scrollbars on every list (1.2.0):** Adds a rounded scrollbar to the Market table, Item Vendor Drawer, and both Trade Map lists. Automatically hides when a list fits on screen, sits clear of `MAP` and `%` columns, and blocks accidental row clicks while dragging.
- **Fresh search & click-to-clear (1.0.0):** Press **Ctrl+F** (layout-aware) from either tab to jump to Market and start a fresh blank search, or **left-click** a populated search box to clear it immediately. *(Both actions erase the current query.)*
- **Clean flat header bands (1.1.0):** Replaces Map & Stock's overlapping gold `9S_TitleFrame` end-caps with the parent mod's own flat accent band on all four header bars.
- **Nameless Market rows hidden (1.1.0):** Hides blank-named game `ItemType` entries in memory before table counts and summaries are built; they return automatically if a future game update names them.

## Requirements & install

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** installed first (hard dependency, not included).
- **BepInEx 6 for Unity IL2CPP** (Windows x64).

1. Close the game and extract **`MapAndStockUX.dll`** into `BepInEx\plugins\MapAndStockUX\` (replace any older copy; keep one copy only).
2. Launch the game and open Map & Stock (`F8`). Do not copy `.pdb`, `.deps.json`, or game/BepInEx DLLs.

## Configuration

Edit `BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg` while the game is closed, then relaunch. Every module can be disabled independently.

| Section | Setting | Default | Effect |
|---|---|---|---|
| `Tooltip` | `EnableSmartTooltip` | `true` | Master toggle for hover-intent delay, scroll-hide, and instant preview key. |
| `Tooltip` | `HoverDelayMs` | `350` | Rest time in ms before a hover card appears (`0`–`2000`; `0` disables delay). |
| `Tooltip` | `HideWhileScrolling` | `true` | Hides the hover card while scrolling, dragging a scrollbar, or right after clicking. |
| `Tooltip` | `InstantPreviewKey` | `Shift` | Key to hold for instant hover cards (`Shift`, `Alt`, or `None`). |
| `Visual` | `EnableScrollbar` | `true` | Draggable rounded scrollbar on all scrollable Map & Stock lists. |
| `Visual` | `EnableHeaderLayoutFix` | `true` | Flat accent header bands instead of the overlapping gold ornament. |
| `Visual` | `HideUnnamedItems` | `true` | Hides blank-named Market entries before table/counter build. |
| `Search` | `EnableFreshSearchShortcut` | `true` | `Ctrl` + search key starts a fresh Market search from either tab. |
| `Search` | `EnableClickToClear` | `true` | Left-clicking a populated Market search box clears it immediately. |
| `Search` | `SearchKey` | `Auto` | Detects the key that types `F` on your layout, or set a Unity `Key` name (e.g. `F`, `U`). |

## Compatibility & troubleshooting

- **Compatible with** [Map & Stock - Compatibility Patch](../map-and-stock-compat-patch/) (they modify separate parts of Map & Stock).
- **Use one search addon at a time:** avoid combining with other addons that modify Map & Stock's search controls.
- **Check `BepInEx\LogOutput.log`** for the single startup summary line (`Map & Stock UX Enhancements 1.2.0 loaded (...)`) or any `did not patch` warning. If a future Map & Stock update renames a member, only that module skips itself.
- **Uninstall:** close the game and delete `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll` (and optionally the `.cfg` file).

## Building & packaging

Copy `Directory.Build.props.example` to `Directory.Build.props` at the repo root, set `GameDir`, and run `dotnet build -c Release` inside `map-and-stock-ux` (requires .NET 6 SDK). All parent access uses reflection (`StockMarket.dll` is not required to build). Release archives include **`MapAndStockUX.dll` and `LICENSE` only**.

## Disclaimer

Unofficial community addon, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
