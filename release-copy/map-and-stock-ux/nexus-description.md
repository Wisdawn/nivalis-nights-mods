# Map & Stock - UX Enhancements

Version 1.0.0.

**Start a fresh Market search from either Map & Stock tab.** This optional addon adds a layout-aware Ctrl+F shortcut and click-to-clear for *Nivalis Nights*.

**Both actions discard the current search text.** They are for starting over, not resuming an existing query.

## What it does

- With Map & Stock open, **Ctrl+F** switches to Market if necessary, clears the query, refreshes the results and puts the cursor in the search box, without changing the category.
- **Left-clicking a populated search box** clears the query immediately and refreshes the results.
- Each feature can be disabled independently. The shortcut key can be changed.

By default, the shortcut tries to use the key that types F on your active keyboard layout. If detection fails, it falls back to physical F. You can also set a fixed key under Settings below.

## Requirements

- **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** must be installed first. It is not included.
- **BepInEx 6 for Unity IL2CPP**, installed for the game. This addon is not for the Mono loader.

Tested in-game with Map & Stock 1.3.0 and BepInEx 6.0.0-be.793 (Unity 2020.3.49f1). A later game or Map & Stock update may need a new release.

Can be installed together with Map & Stock - Compatibility Patch; they change different parts of Map & Stock.

This is a search addon, not a fix for Map & Stock loading crashes.

## Install

1. Install the requirements. If setting up BepInEx for the first time, follow its Unity IL2CPP instructions, launch the game once, then close it.
2. Create `BepInEx\plugins\MapAndStockUX\` inside the game's installation folder.
3. Put **`MapAndStockUX.dll`** in that folder and launch the game.

Use the release DLL; no source build is needed. Do not install `.pdb`, `.deps.json`, or game/BepInEx DLLs from a build folder.

## Use

Open Map & Stock using its own controls. From either tab, hold **Ctrl** and press the key that types **F**, then type a new query in Market. The addon does not open a closed Map & Stock window.

To start over with the mouse, left-click the populated Market search box. To keep normal click-to-edit behavior, turn off `EnableClickToClear` as described below.

## Settings

After the first launch, close the game, then open BepInEx\config\wisdawn.nivalis.mapandstock.ux.cfg. Edit the **[Search]** section and restart the game.

| Setting | Default | What to change |
|---|---|---|
| `EnableFreshSearchShortcut` | `true` | Set to `false` to disable the fresh-search shortcut. |
| `EnableClickToClear` | `true` | Set to `false` to stop clicks from clearing existing queries. |
| `SearchKey` | `Auto` | Leave for layout detection, or use a physical key name such as `F` or `U`. Hold Ctrl with the chosen key. |

Invalid key names fall back to `Auto` with a warning in the BepInEx log. Setting both feature switches to `false` disables this addon's patches.

## Compatibility and help

- **Use one search addon at a time:** Market Search also changes Map & Stock's search, and using both together is untested.
- **Shortcut not working?** Open Map & Stock first, check that the shortcut is enabled, and try `SearchKey = F` with a restart.
- **No effect?** Check that Map & Stock is installed and look in the BepInEx log for this addon's load message or a `did not patch` warning. Missing or renamed Map & Stock members can prevent patching.
- **Footer shows the wrong key?** With a manual override, the footer may still say `Ctrl+F`. Use your configured key instead.

## Uninstall

Close the game and remove `MapAndStockUX.dll` from its plugin folder. You can keep Map & Stock installed.

## Disclaimer

Unofficial community addon, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
