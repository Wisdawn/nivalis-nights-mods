using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MapAndStockUX;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("nivalisnights.stockmarket", BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Nivalis Nights.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "wisdawn.nivalis.mapandstock.ux";
    public const string Name = "Map & Stock UX Enhancements";
    public const string Version = "1.0.0";

    public override void Load()
    {
        SearchUX.Log = Log;

        var freshSearch = Config.Bind(
            "Search",
            "EnableFreshSearchShortcut",
            true,
            "Ctrl+<SearchKey> switches to Market, clears any existing query, and focuses search without cycling categories.");

        var clickToClear = Config.Bind(
            "Search",
            "EnableClickToClear",
            true,
            "Clicking a populated Market search box clears it immediately.");

        var searchKeyCfg = Config.Bind(
            "Search",
            "SearchKey",
            "Auto",
            "Key paired with Ctrl for fresh search. 'Auto' detects whichever physical key types 'F' on your active keyboard layout (QWERTY, Workman, Dvorak, Colemak, AZERTY, etc.), falling back to physical F. Set a Unity InputSystem Key name (e.g. F, U) to override.");

        string rawKey = searchKeyCfg.Value?.Trim();
        if (string.IsNullOrEmpty(rawKey) || string.Equals(rawKey, "Auto", StringComparison.OrdinalIgnoreCase))
        {
            SearchUX.AutoSearchKey = true;
            SearchUX.SearchKey = Key.F;
        }
        else if (Enum.TryParse<Key>(rawKey, true, out var parsedKey) && parsedKey != Key.None)
        {
            SearchUX.AutoSearchKey = false;
            SearchUX.SearchKey = parsedKey;
        }
        else
        {
            Log.LogWarning($"Invalid SearchKey '{rawKey}'; falling back to Auto.");
            SearchUX.AutoSearchKey = true;
            SearchUX.SearchKey = Key.F;
        }

        SearchUX.EnableFreshSearch = freshSearch.Value;
        SearchUX.EnableClickToClear = clickToClear.Value;

        if (!SearchUX.EnableFreshSearch && !SearchUX.EnableClickToClear)
        {
            Log.LogInfo($"Map & Stock UX Enhancements {Version} loaded (all features disabled in config).");
            return;
        }

        if (!SearchUX.Bind(out var why))
        {
            Log.LogWarning("Map & Stock UX Enhancements did not patch: " + why);
            return;
        }

        var harmony = new Harmony(Guid);
        if (SearchUX.EnableFreshSearch)
        {
            harmony.Patch(SearchUX.Tick, postfix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.AfterTick)));
            harmony.Patch(SearchUX.MarketUpdate, prefix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.BeforeMarketUpdate)));
            if (SearchUX.UpdateFooter != null)
                harmony.Patch(SearchUX.UpdateFooter, postfix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.AfterFooter)));
            if (SearchUX.NextCategory != null)
                harmony.Patch(SearchUX.NextCategory, prefix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.BlockCategoryWhileSearching)));
        }

        if (SearchUX.EnableClickToClear)
        {
            harmony.Patch(SearchUX.UpdateFilters, prefix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.BeforeFilters)));
            harmony.Patch(SearchUX.UpdateFilters, postfix: new HarmonyMethod(typeof(SearchUX), nameof(SearchUX.AfterFilters)));
        }

        string keyDesc = SearchUX.AutoSearchKey ? "Auto" : SearchUX.SearchKey.ToString();
        Log.LogInfo($"Map & Stock UX Enhancements {Version} loaded (SearchKey={keyDesc}, FreshSearch={SearchUX.EnableFreshSearch}, ClickToClear={SearchUX.EnableClickToClear}).");
    }
}

internal static class SearchUX
{
    public static ManualLogSource Log;
    public static bool EnableFreshSearch;
    public static bool EnableClickToClear;
    public static bool AutoSearchKey = true;
    public static Key SearchKey = Key.F;

    private static Type _controller;
    private static Type _market;
    private static Type _tab;
    private static FieldInfo _open;
    private static FieldInfo _tabField;
    private static FieldInfo _marketField;
    private static FieldInfo _typedText;
    private static FieldInfo _typedBuffer;
    private static FieldInfo _search;
    private static FieldInfo _searchBox;
    private static FieldInfo _footer;
    private static MethodInfo _switchTab;
    private static MethodInfo _setTyping;
    private static MethodInfo _updateSearchText;
    private static MethodInfo _refilter;
    private static MethodInfo _findKeyOnLayout;
    private static PropertyInfo _displayNameProp;
    private static PropertyInfo _nameProp;

    private static IntPtr _cachedKbPtr;
    private static float _nextAutoResolveAt = -1f;
    private static ButtonControl _cachedAutoControl;
    private static string _loggedAutoKey;

    private static bool _cleared;
    private static bool _hinted;
    private static bool _warned;

    public static MethodInfo Tick { get; private set; }
    public static MethodInfo MarketUpdate { get; private set; }
    public static MethodInfo UpdateFilters { get; private set; }
    public static MethodInfo UpdateFooter { get; private set; }
    public static MethodInfo NextCategory { get; private set; }

    public static bool Bind(out string why)
    {
        _controller = AccessTools.TypeByName("StockMarket.Controller");
        _market = AccessTools.TypeByName("StockMarket.MarketTab");
        _tab = AccessTools.TypeByName("StockMarket.Tab");
        if (_controller == null || _market == null || _tab == null)
        {
            why = "StockMarket types were not found.";
            return false;
        }

        Tick = AccessTools.Method(_controller, "Tick");
        MarketUpdate = AccessTools.Method(_market, "Update");
        UpdateFilters = AccessTools.Method(_market, "UpdateFilters");
        UpdateFooter = AccessTools.Method(_controller, "UpdateFooter");
        NextCategory = AccessTools.Method(_market, "NextCategory");
        _open = AccessTools.Field(_controller, "open");
        _tabField = AccessTools.Field(_controller, "tab");
        _marketField = AccessTools.Field(_controller, "market");
        _typedText = AccessTools.Field(_controller, "TypedText");
        _typedBuffer = AccessTools.Field(_controller, "typedBuffer");
        _search = AccessTools.Field(_market, "search");
        _searchBox = AccessTools.Field(_market, "searchBox");
        _footer = AccessTools.Field(_controller, "footer");
        _switchTab = AccessTools.Method(_controller, "SwitchTab");
        _setTyping = AccessTools.PropertySetter(_market, "Typing");
        _updateSearchText = AccessTools.Method(_market, "UpdateSearchText");
        _refilter = AccessTools.Method(_market, "Refilter");

        _findKeyOnLayout = AccessTools.Method(typeof(Keyboard), "FindKeyOnCurrentKeyboardLayout", new[] { typeof(string) });
        _displayNameProp = AccessTools.Property(typeof(InputControl), "displayName");
        _nameProp = AccessTools.Property(typeof(InputControl), "name");

        if (Tick == null || MarketUpdate == null || UpdateFilters == null || _search == null || _switchTab == null)
        {
            why = "One or more expected StockMarket members were renamed or removed.";
            return false;
        }

        why = null;
        return true;
    }

    public static void AfterTick()
    {
        if (IsOpen() && !_hinted)
        {
            _hinted = true;
            try { UpdateFooter?.Invoke(null, null); } catch { }
        }
        if (!IsOpen() || !SearchChord() || OnMarket()) return;
        ShowMarket();
        BeginFresh(Market());
    }

    public static bool BeforeMarketUpdate(object __instance, ref string __result)
    {
        if (!SearchChord()) return true;
        BeginFresh(__instance);
        __result = null;
        return false;
    }

    public static void BeforeFilters(object __instance)
    {
        if (!ClickOnBox(__instance)) return;
        if (Query(__instance).Length == 0) return;
        SetQuery(__instance, "");
        DropTypedCharacter();
        _cleared = true;
    }

    public static void AfterFilters(object __instance)
    {
        if (!_cleared) return;
        _cleared = false;
        Refilter(__instance);
        Paint(__instance);
    }

    public static void AfterFooter()
    {
        var footer = _footer == null ? null : _footer.GetValue(null);
        if (footer == null) return;
        var prop = footer.GetType().GetProperty("text");
        if (prop == null) return;
        var text = prop.GetValue(footer) as string;
        if (string.IsNullOrEmpty(text) || text.Contains("Ctrl+F: new search")) return;
        if (text.Contains("Ctrl+F: search"))
            prop.SetValue(footer, text.Replace("Ctrl+F: search", "Ctrl+F: new search"));
        else if (text.Contains("Tab: market"))
            prop.SetValue(footer, text + "   \u00b7   Ctrl+F: new search");
    }

    public static bool BlockCategoryWhileSearching()
    {
        return !SearchChord();
    }

    private static bool SearchChord()
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        bool ctrl = SafeIsPressed(kb, Key.LeftCtrl) || SafeIsPressed(kb, Key.RightCtrl);
        if (!ctrl) return false;

        var keyCtrl = ResolveSearchControl(kb);
        try { return keyCtrl != null && keyCtrl.wasPressedThisFrame; }
        catch { return false; }
    }

    private static bool SafeIsPressed(Keyboard kb, Key key)
    {
        try
        {
            var ctrl = kb[key];
            return ctrl != null && ctrl.isPressed;
        }
        catch { return false; }
    }

    private static ButtonControl ResolveSearchControl(Keyboard kb)
    {
        if (!AutoSearchKey)
        {
            try { return kb[SearchKey]; }
            catch { return null; }
        }

        float now = Time.unscaledTime;
        if (_cachedAutoControl != null && kb.Pointer == _cachedKbPtr && now < _nextAutoResolveAt)
            return _cachedAutoControl;

        _cachedKbPtr = kb.Pointer;
        _nextAutoResolveAt = now + 2f;

        ButtonControl resolved = null;
        string source = "fallback";

        if (_findKeyOnLayout != null)
        {
            try
            {
                resolved = _findKeyOnLayout.Invoke(kb, new object[] { "f" }) as ButtonControl;
                if (resolved != null) source = "layout";
            }
            catch { }
        }

        if (resolved == null && _displayNameProp != null)
        {
            for (int i = (int)Key.A; i <= (int)Key.Z; i++)
            {
                try
                {
                    var candidate = kb[(Key)i];
                    if (candidate == null) continue;
                    var dn = _displayNameProp.GetValue(candidate) as string;
                    if (string.Equals(dn, "F", StringComparison.OrdinalIgnoreCase))
                    {
                        resolved = candidate;
                        source = "displayName";
                        break;
                    }
                }
                catch { }
            }
        }

        if (resolved == null)
        {
            try { resolved = kb[Key.F]; }
            catch { }
        }

        _cachedAutoControl = resolved;

        if (resolved != null)
        {
            string keyName = (_nameProp?.GetValue(resolved) as string) ?? "?";
            string display = (_displayNameProp?.GetValue(resolved) as string) ?? "?";
            string summary = $"{keyName} (display='{display}', via {source})";
            if (_loggedAutoKey != summary)
            {
                _loggedAutoKey = summary;
                Log?.LogInfo("Auto-resolved search key for 'F': " + summary);
            }
        }

        return resolved;
    }

    private static bool ClickOnBox(object market)
    {
        var mouse = Mouse.current;
        var box = _searchBox == null ? null : _searchBox.GetValue(market) as RectTransform;
        if (mouse == null || box == null || !mouse.leftButton.wasPressedThisFrame) return false;
        if (!box.gameObject.activeInHierarchy) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(box, mouse.position.ReadValue());
    }

    private static void BeginFresh(object market)
    {
        if (market == null) return;
        SetQuery(market, "");
        DropTypedCharacter();
        try { _setTyping?.Invoke(market, new object[] { true }); }
        catch (Exception e) { Warn(e); }
        Paint(market);
        Refilter(market);
    }

    private static void ShowMarket()
    {
        try { _switchTab.Invoke(null, new[] { Enum.ToObject(_tab, 0) }); }
        catch (Exception e) { Warn(e); }
    }

    private static void Refilter(object market)
    {
        try { _refilter?.Invoke(market, new object[] { true }); }
        catch (Exception e) { Warn(e); }
    }

    private static void Paint(object market)
    {
        try { _updateSearchText?.Invoke(market, null); }
        catch (Exception e) { Warn(e); }
    }

    private static void DropTypedCharacter()
    {
        if (_typedText != null) _typedText.SetValue(null, null);
        var buffer = _typedBuffer == null ? null : _typedBuffer.GetValue(null);
        if (buffer == null) return;
        var clear = buffer.GetType().GetMethod("Clear", Type.EmptyTypes);
        clear?.Invoke(buffer, null);
    }

    private static string Query(object market) => _search.GetValue(market) as string ?? "";
    private static void SetQuery(object market, string value) => _search.SetValue(market, value);
    private static bool IsOpen() => _open != null && _open.GetValue(null) is bool open && open;
    private static bool OnMarket()
    {
        var tab = _tabField == null ? null : _tabField.GetValue(null);
        return tab != null && Convert.ToInt32(tab) == 0;
    }
    private static object Market() => _marketField == null ? null : _marketField.GetValue(null);

    private static void Warn(Exception e)
    {
        if (_warned) return;
        _warned = true;
        Debug.LogWarning("[Map & Stock UX] " + e.GetBaseException().Message);
    }
}
