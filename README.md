# Nivalis Nights Mods

Standalone BepInEx 6 (Unity IL2CPP, win-x64) companion plugins for *Nivalis Nights*.

## Mods
- **[map-and-stock-compat-patch](map-and-stock-compat-patch/)** — Runtime fix for Map & Stock's `ObjectTag.get_HashCode()` crash on Update #10+ ("Loading market data…" hang). Auto-disables if fixed upstream.
- **[map-and-stock-ux](map-and-stock-ux/)** — Optional UX enhancements for Map & Stock (fresh `Ctrl+F` search from either tab, click-to-clear, configurable hotkey).

## Building Locally
Copy `Directory.Build.props.example` to `Directory.Build.props` (gitignored), set `<GameDir>` to your *Nivalis Nights* install directory, and run `dotnet build -c Release` inside any mod folder.

## License
MIT — Copyright (c) 2026 wisdawn.
