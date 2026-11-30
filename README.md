# Nivalis Nights Mods

Standalone BepInEx 6 (Unity IL2CPP, win-x64) companion plugins for *Nivalis Nights*.

## Mods
- **[map-and-stock-compat-patch](map-and-stock-compat-patch/)** — Runtime fix for Map & Stock's `ObjectTag.get_HashCode()` crash on Update #10+ ("Loading market data…" hang). Auto-disables if fixed upstream.
- **[map-and-stock-ux](map-and-stock-ux/)** — Optional UX enhancements for Map & Stock (fresh `Ctrl+F` search from either tab, click-to-clear, configurable hotkey).

## Installation
**[Map & Stock](https://www.nexusmods.com/nivalisnights/mods/84) is a hard dependency** — install it first; neither plugin works without it.

1. Install [BepInEx 6](https://github.com/BepInEx/BepInEx) for the game if you have not already (run the game once, then close it).
2. Copy **only the mod DLL** into its own folder under `BepInEx\plugins\<mod>\`, i.e. `BepInEx\plugins\MapAndStockCompatPatch\MapAndStockCompatPatch.dll` and/or `BepInEx\plugins\MapAndStockUX\MapAndStockUX.dll`. Do **not** copy `deps.json`, `.pdb`, or any game/BepInEx DLL — those are already provided by the game and BepInEx.
3. Launch the game.

When packaging a release archive, include `LICENSE` alongside the mod DLL. Do not ship `.pdb`, `.deps.json`, or any game or BepInEx DLL.

Tested with Map & Stock 1.3.0, BepInEx 6.0.0-be.793, and Unity 2020.3.49f1.

## Building Locally
Copy `Directory.Build.props.example` to `Directory.Build.props` (gitignored), set `<GameDir>` to your *Nivalis Nights* install directory, and run `dotnet build -c Release` inside any mod folder.

## Disclaimer
These are unofficial, community-made mods. They are **not affiliated with or endorsed by** the developers of *Nivalis Nights* or the author of Map & Stock (RNGKZK). Use at your own risk.

## License
MIT — Copyright (c) 2026 wisdawn.
