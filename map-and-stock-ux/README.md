---
authored_by: tool-ux
completed_at: "2026-12-06T21:56:27.3575364Z"
authority_basis: "User-directed docs-only upload pilot, S1; source-based README revision"
---

# Map & Stock - UX Enhancements

**Start a new Market search without switching tabs by hand.** This optional search addon for **[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84)** in *Nivalis Nights* adds a fresh-search shortcut and click-to-clear.

**The shortcut and click-to-clear erase the current search text.** Use them to start over, not to resume editing an existing query.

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

## Configuration

After the first launch, close the game. In `BepInEx\config\`, open the file whose name ends in `.nivalis.mapandstock.ux.cfg` and edit the **[Search]** section. Restart the game to apply changes.

| Setting | Default | Effect |
|---|---|---|
| `EnableFreshSearchShortcut` | `true` | Enables Ctrl plus the search key for a new, blank search. |
| `EnableClickToClear` | `true` | Enables immediate clearing when you left-click a populated search box. |
| `SearchKey` | `Auto` | Tries to find the key that types F; falls back to physical F. Set a Unity Input System key name such as `F` or `U` for a physical-key override. Ctrl is still required. |

Invalid key names fall back to `Auto` and produce a warning in the BepInEx log. Set both feature switches to `false` to disable this addon's patches without removing its DLL.

## Compatibility and troubleshooting

- **Use one search addon at a time.** Market Search patches the same Map & Stock search methods. Avoid installing it alongside this addon; combined behavior has not been verified.
- **Shortcut does nothing:** open Map & Stock first, check that `EnableFreshSearchShortcut` is `true`, and try `SearchKey = F` as a physical-key override. Restart after editing the config.
- **Clicking erases text you wanted to keep:** set `EnableClickToClear = false` and restart.
- **No search changes after installation:** confirm Map & Stock is installed and check the BepInEx log for this addon's load message or a `did not patch` warning. Renamed or missing Map & Stock members can prevent patching; this addon is not a loading-crash fix.
- **Using a key override:** the Market footer may still say `Ctrl+F`; follow your configured key, not that hint.

No exact game or Map & Stock version compatibility range is established here. An upstream update may require a new addon release.

## Uninstall

Close the game and remove `MapAndStockUX.dll` from its plugin folder. Leave Map & Stock installed if you still use it.

## Building and packaging

For source builds, copy the repository's `Directory.Build.props.example` to `Directory.Build.props` at the repository root and set `GameDir` to your game installation folder. With the .NET 6 SDK and the referenced game/BepInEx assemblies available, run `dotnet build -c Release` in `map-and-stock-ux`.

A player release archive should contain **`MapAndStockUX.dll` and the repository's `LICENSE` only**. Do not include `.pdb`, `.deps.json`, or game/BepInEx assemblies.

## Disclaimer

Unofficial community mod, not affiliated with or endorsed by the developers of *Nivalis Nights* or the author of Map & Stock. Use at your own risk.
