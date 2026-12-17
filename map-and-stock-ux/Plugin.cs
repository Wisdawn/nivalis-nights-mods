using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace MapAndStockUX;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("nivalisnights.stockmarket", BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Nivalis Nights.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "wisdawn.nivalis.mapandstock.ux";
    public const string Name = "Map & Stock UX Enhancements";
    public const string Version = "1.2.0";

    public override void Load()
    {
        SearchUX.Log = Log;
        HeaderLayoutFix.Log = Log;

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

        var headerFixCfg = Config.Bind(
            "Visual",
            "EnableHeaderLayoutFix",
            true,
            "Replaces Map & Stock's gold TitleBar ornament (the sliced 9S_TitleFrame sprite whose angled end-caps overlap the Market ITEM label, Trade Map route and vendor headers) with a flat accent band - the same fallback style the parent uses when its title sprite is unavailable. All label positions stay as the parent built them. Set false to see the unmodified ornaments.");

        var hideUnnamedCfg = Config.Bind(
            "Visual",
            "HideUnnamedItems",
            true,
            "Hides Market entries whose display name is blank (the game ships a few ItemType entries with an empty Name; Map & Stock shows them as nameless rows at the top of the list). Removal happens in memory before the table, chip counts and summary are built. Set false to show them again.");

        var enableScrollbarCfg = Config.Bind(
            "Visual",
            "EnableScrollbar",
            true,
            "Adds a draggable scrollbar strip on the right edge of every Map & Stock list (Market table, item drawer, Trade Map lists). Dragging or clicking the strip scrolls the list and suppresses row hover/click while the pointer is on it. Set false to remove the scrollbar.");

        var smartTooltipCfg = Config.Bind(
            "Tooltip",
            "EnableSmartTooltip",
            true,
            "Master switch for the hover-intent tooltip behaviour: dwell delay before a tooltip appears, hide while scrolling, and an instant-preview modifier key. Set false for the unmodified Map & Stock tooltip.");

        var hoverDelayCfg = Config.Bind(
            "Tooltip",
            "HoverDelayMs",
            350,
            "Milliseconds the pointer must rest on the same row before its tooltip appears (0..2000). Moving more than ~6 px restarts the wait. 0 disables the dwell delay while keeping scroll hiding.");

        var hideWhileScrollingCfg = Config.Bind(
            "Tooltip",
            "HideWhileScrolling",
            true,
            "Hide the tooltip while a Map & Stock list is scrolling or its scrollbar is being dragged, and keep it hidden briefly after a click.");

        var instantKeyCfg = Config.Bind(
            "Tooltip",
            "InstantPreviewKey",
            "Shift",
            "Hold this key to show the tooltip immediately, bypassing the hover delay. Accepts Shift, Alt, or None.");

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
        HeaderLayoutFix.Enabled = headerFixCfg.Value;
        UnnamedItemsFilter.Log = Log;
        UnnamedItemsFilter.Enabled = hideUnnamedCfg.Value;
        ScrollbarFix.Log = Log;
        ScrollbarFix.Enabled = enableScrollbarCfg.Value;
        TooltipUX.Log = Log;
        TooltipUX.Enabled = smartTooltipCfg.Value;
        TooltipUX.HoverDelayMs = Mathf.Clamp(hoverDelayCfg.Value, 0, 2000);
        TooltipUX.HideWhileScrolling = hideWhileScrollingCfg.Value;
        TooltipUX.SetInstantKey(instantKeyCfg.Value);

        var harmony = new Harmony(Guid);
        string searchStatus;
        bool searchActive = SearchUX.EnableFreshSearch || SearchUX.EnableClickToClear;

        if (!searchActive)
        {
            searchStatus = "disabled in config";
        }
        else if (!SearchUX.Bind(out var why))
        {
            searchStatus = "did not patch: " + why;
            Log.LogWarning("Map & Stock UX Enhancements search features did not patch: " + why);
        }
        else
        {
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
            searchStatus = $"SearchKey={keyDesc}, FreshSearch={SearchUX.EnableFreshSearch}, ClickToClear={SearchUX.EnableClickToClear}";
        }

        string visualStatus;
        if (!HeaderLayoutFix.Enabled)
        {
            visualStatus = "disabled in config";
        }
        else if (!HeaderLayoutFix.Bind(out var visualWhy))
        {
            visualStatus = "did not patch: " + visualWhy;
            Log.LogWarning("[HeaderLayoutFix] did not patch: " + visualWhy);
        }
        else
        {
            try
            {
                harmony.Patch(HeaderLayoutFix.TitleBar, postfix: new HarmonyMethod(typeof(HeaderLayoutFix), nameof(HeaderLayoutFix.AfterTitleBar)));
                visualStatus = "HeaderLayoutFix=applied (flat accent bands; see [HeaderLayoutFix] log lines when the overlay builds)";
            }
            catch (Exception e)
            {
                visualStatus = "did not patch: " + e.GetBaseException().Message;
                Log.LogWarning("[HeaderLayoutFix] did not patch: " + e.GetBaseException().Message);
            }
        }

        string unnamedStatus;
        if (!UnnamedItemsFilter.Enabled)
        {
            unnamedStatus = "HideUnnamedItems=disabled in config";
        }
        else if (!UnnamedItemsFilter.Bind(out var unnamedWhy))
        {
            unnamedStatus = "HideUnnamedItems=did not patch: " + unnamedWhy;
            Log.LogWarning("[UnnamedItemsFilter] did not patch: " + unnamedWhy);
        }
        else
        {
            try
            {
                harmony.Patch(UnnamedItemsFilter.MarketOnData, prefix: new HarmonyMethod(typeof(UnnamedItemsFilter), nameof(UnnamedItemsFilter.BeforeOnData)));
                unnamedStatus = "HideUnnamedItems=applied";
            }
            catch (Exception e)
            {
                unnamedStatus = "HideUnnamedItems=did not patch: " + e.GetBaseException().Message;
                Log.LogWarning("[UnnamedItemsFilter] did not patch: " + e.GetBaseException().Message);
            }
        }

        string scrollbarStatus;
        if (!ScrollbarFix.Enabled)
        {
            scrollbarStatus = "EnableScrollbar=disabled in config";
        }
        else if (!ScrollbarFix.Bind(out var scrollbarWhy))
        {
            scrollbarStatus = "EnableScrollbar=did not patch: " + scrollbarWhy;
            Log.LogWarning("[ScrollbarFix] did not patch: " + scrollbarWhy);
        }
        else
        {
            try
            {
                harmony.Patch(ScrollbarFix.RefreshMethod, postfix: new HarmonyMethod(typeof(ScrollbarFix), nameof(ScrollbarFix.AfterRefresh)));
                harmony.Patch(ScrollbarFix.UpdateMethod, prefix: new HarmonyMethod(typeof(ScrollbarFix), nameof(ScrollbarFix.BeforeUpdate)));
                harmony.Patch(ScrollbarFix.UpdateMethod, postfix: new HarmonyMethod(typeof(ScrollbarFix), nameof(ScrollbarFix.AfterUpdate)));
                scrollbarStatus = "EnableScrollbar=applied";
            }
            catch (Exception e)
            {
                scrollbarStatus = "EnableScrollbar=did not patch: " + e.GetBaseException().Message;
                Log.LogWarning("[ScrollbarFix] did not patch: " + e.GetBaseException().Message);
            }
        }

        string tooltipStatus;
        if (!TooltipUX.Enabled)
        {
            tooltipStatus = "EnableSmartTooltip=disabled in config";
        }
        else if (!TooltipUX.Bind(out var tooltipWhy))
        {
            tooltipStatus = "EnableSmartTooltip=did not patch: " + tooltipWhy;
            Log.LogWarning("[TooltipUX] did not patch: " + tooltipWhy);
        }
        else
        {
            try
            {
                harmony.Patch(TooltipUX.ShowMethod, prefix: new HarmonyMethod(typeof(TooltipUX), nameof(TooltipUX.BeforeShow)));
                harmony.Patch(TooltipUX.HideMethod, postfix: new HarmonyMethod(typeof(TooltipUX), nameof(TooltipUX.AfterHide)));
                tooltipStatus = $"EnableSmartTooltip=applied (HoverDelayMs={TooltipUX.HoverDelayMs}, HideWhileScrolling={TooltipUX.HideWhileScrolling}, InstantPreviewKey={instantKeyCfg.Value?.Trim()})";
            }
            catch (Exception e)
            {
                tooltipStatus = "EnableSmartTooltip=did not patch: " + e.GetBaseException().Message;
                Log.LogWarning("[TooltipUX] did not patch: " + e.GetBaseException().Message);
            }
        }

        Log.LogInfo($"Map & Stock UX Enhancements {Version} loaded ({searchStatus}; {visualStatus}; {unnamedStatus}; {scrollbarStatus}; {tooltipStatus}).");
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

/// <summary>
/// Removes Map &amp; Stock's gold TitleBar ornament.
///
/// Every parent header bar is built through Ui.TitleBar, which draws the game's 9S_TitleFrame sprite
/// (1680x256, sliced with 685 px side borders and zero vertical borders). The angled gold end-caps live
/// in those borders and render 46-138 canvas units wide and half the bar height tall on bars only
/// 26-46 units high, crossing the Market ITEM label, the Trade Map ROUTE and vendor-name headers and the
/// item-drawer header. A compact-cap sprite variant fixed the text overlap but left the wide Market
/// header background visibly worse (stretched hatch pattern), so this version removes the ornament and
/// falls back to the parent's own flat style: Ui.get_White() sprite, Image.Type.Simple, colour =
/// Theme.Accent at alpha 0.12 - exactly what Ui.TitleBar emits when Theme.TitleSprite is unavailable.
/// RectTransform, raycast flags, sibling order and every label position are left untouched, so column
/// alignment, sorting hit areas and map/vendor interactions stay as the parent built them.
/// </summary>
internal static class HeaderLayoutFix
{
    public static ManualLogSource Log;
    public static bool Enabled;

    private static Type _uiType;
    private static Type _themeType;
    private static MethodInfo _titleBar;
    private static MethodInfo _whiteGetter;
    private static FieldInfo _accentField;
    private static bool _warned;
    private static int _flattened;

    public static MethodInfo TitleBar => _titleBar;

    public static bool Bind(out string why)
    {
        _uiType = AccessTools.TypeByName("StockMarket.Ui");
        _themeType = AccessTools.TypeByName("StockMarket.Theme");
        if (_uiType == null || _themeType == null)
        {
            why = "StockMarket Ui/Theme types were not found.";
            return false;
        }
        _titleBar = AccessTools.Method(_uiType, "TitleBar", new[] { typeof(Transform), typeof(string) });
        _whiteGetter = AccessTools.PropertyGetter(_uiType, "White");
        _accentField = _themeType.GetField("Accent", BindingFlags.Public | BindingFlags.Static);
        if (_titleBar == null || _accentField == null)
        {
            why = "Ui.TitleBar or Theme.Accent was renamed or removed.";
            return false;
        }
        if (_titleBar.ReturnType != typeof(Image))
        {
            why = "Ui.TitleBar no longer returns UnityEngine.UI.Image.";
            return false;
        }
        why = null;
        return true;
    }

    // Postfix for StockMarket.Ui.TitleBar(Transform, string) -> Image: replace the ornament with the
    // parent's flat accent band on every bar (Market HeaderBar, drawer HeadBar, Map GpsBar/SectionBar).
    public static void AfterTitleBar(Image __result)
    {
        if (!Enabled || __result == null) return;
        try
        {
            Color accent = new Color(1f, 1f, 1f, 1f);
            if (_accentField.GetValue(null) is Color c) accent = c;
            Sprite white = null;
            try { white = _whiteGetter?.Invoke(null, null) as Sprite; } catch { }
            __result.sprite = white;
            __result.type = Image.Type.Simple;
            __result.color = new Color(accent.r, accent.g, accent.b, 0.12f);
            _flattened++;
            var rt = __result.rectTransform;
            Log?.LogInfo($"[HeaderLayoutFix] flat title bar: {(rt != null ? rt.name : "?")} (gold ornament replaced with flat accent band; total={_flattened}).");
        }
        catch (Exception e)
        {
            Warn("TitleBar postfix", e);
        }
    }

    private static void Warn(string where, Exception e)
    {
        if (_warned) return;
        _warned = true;
        var msg = $"[HeaderLayoutFix] {where} failed: {e.GetBaseException().Message}";
        try { Log?.LogWarning(msg); } catch { }
        try { Debug.LogWarning(msg); } catch { }
    }
}

/// <summary>
/// Hides Market entries whose display name is blank (the game ships a few ItemType entries with an
/// empty Name and Map &amp; Stock renders them as nameless rows that sort to the top). Runs as a prefix on
/// MarketTab.OnData, before RebuildFilters and before the rows/summary are computed from the static
/// Controller.Commodities list, so category/tag chip counts, favourites info and the "Showing X of Y"
/// summary all agree. Re-runs on every OnData so a periodic refresh cannot reintroduce hidden entries.
/// All access is by reflection and fully guarded; a missing member logs and skips.
/// </summary>
internal static class UnnamedItemsFilter
{
    public static ManualLogSource Log;
    public static bool Enabled;

    private static FieldInfo _commodities;
    private static FieldInfo _name;
    private static MethodBase _marketOnData;
    private static bool _warned;
    private static bool _logged;

    public static MethodBase MarketOnData => _marketOnData;

    public static bool Bind(out string why)
    {
        var controller = AccessTools.TypeByName("StockMarket.Controller");
        var commodity = AccessTools.TypeByName("StockMarket.Commodity");
        var market = AccessTools.TypeByName("StockMarket.MarketTab");
        _commodities = controller?.GetField("Commodities", BindingFlags.Public | BindingFlags.Static);
        _name = commodity?.GetField("Name", BindingFlags.Public | BindingFlags.Instance);
        _marketOnData = market != null ? AccessTools.Method(market, "OnData", Type.EmptyTypes) : null;
        if (_commodities == null || _name == null || _marketOnData == null)
        {
            why = "Controller.Commodities, Commodity.Name or MarketTab.OnData was renamed or removed.";
            return false;
        }
        why = null;
        return true;
    }

    public static void BeforeOnData()
    {
        if (!Enabled) return;
        try
        {
            var list = _commodities.GetValue(null) as System.Collections.IList;
            if (list == null || list.Count == 0) return; // data not populated yet; OnData will run again
            int before = list.Count;
            int removed = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                object item = list[i];
                string name = item == null ? null : _name.GetValue(item) as string;
                if (string.IsNullOrWhiteSpace(name))
                {
                    list.RemoveAt(i);
                    removed++;
                }
            }
            // OnData runs on every refresh and Controller.Commodities is repopulated each time, so the
            // filter legitimately removes the same entries repeatedly; log the outcome only once.
            if (!_logged)
            {
                if (removed > 0)
                    Log?.LogInfo($"[UnnamedItemsFilter] hid {removed} nameless market entr{(removed == 1 ? "y" : "ies")} ({before} -> {before - removed} items). Set Visual/HideUnnamedItems=false to keep them.");
                else
                    Log?.LogInfo("[UnnamedItemsFilter] no nameless market entries found.");
                _logged = true;
            }
        }
        catch (Exception e)
        {
            Warn("OnData prefix", e);
        }
    }

    private static void Warn(string where, Exception e)
    {
        if (_warned) return;
        _warned = true;
        var msg = $"[UnnamedItemsFilter] {where} failed: {e.GetBaseException().Message}";
        try { Log?.LogWarning(msg); } catch { }
        try { Debug.LogWarning(msg); } catch { }
    }
}
