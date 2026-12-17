using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MapAndStockUX;

/// <summary>
/// Adds a draggable rounded scrollbar (plain Image + Mouse.current polling, no UnityEngine.UI.Scrollbar)
/// to every StockMarket.VList instance: Market table, item drawer list and Trade Map lists.
/// The bar lives in the parent panel's right gutter (outside the Viewport mask) so it never overlaps
/// row content such as the drawer's MAP button or the Trade Map % column.
/// All parent access is reflection-based; a missing member logs once and skips the module.
/// </summary>
internal static class ScrollbarFix
{
    public static ManualLogSource Log;
    public static bool Enabled;

    /// <summary>True while any VList scrollbar is being dragged (read by TooltipUX).</summary>
    public static bool IsDraggingAny { get; private set; }

    private sealed class BarState
    {
        public GameObject TrackGo;
        public RectTransform TrackRt;
        public RectTransform ThumbRt;
        public Image TrackImage;
        public Image ThumbImage;
        public readonly List<RectTransform> GripRts = new List<RectTransform>();
        public bool BarBuilt;
        public bool TrackActive;
        public bool Dragging;
        public float DragGrabOffsetY;
        public float ThumbH;
        public float Travel;
        public float MaxScroll;
        public float BarWidth;
    }

    private const float TrackVerticalMargin = 2f;
    private const float IdleAlpha = 0.55f;
    private const float HoverAlpha = 0.80f;
    private const float DragAlpha = 0.98f;
    private const float TrackAlpha = 0.16f;
    private const float GripAlpha = 0.40f;
    private const float GripHeight = 1.5f;
    private const float MinGripWidth = 3f;

    private static readonly ConditionalWeakTable<object, BarState> States = new ConditionalWeakTable<object, BarState>();
    private static readonly List<WeakReference<object>> TrackedLists = new List<WeakReference<object>>();
    private static readonly HashSet<int> DraggingIds = new HashSet<int>();
    private static bool _warned;

    private static Type _vlistType;
    private static MethodInfo _updateMethod;
    private static MethodInfo _refreshMethod;
    private static MethodInfo _recolorMethod;
    private static MethodInfo _maxScrollGetter;
    private static FieldInfo _viewportField;
    private static FieldInfo _rowHeightField;
    private static FieldInfo _countField;
    private static FieldInfo _scrollField;
    private static FieldInfo _hoveredField;
    private static MethodInfo _uiContains;
    private static MethodInfo _uiToLocal;
    private static MethodInfo _whiteGetter;
    private static MethodInfo _makeRounded;
    private static FieldInfo _accentField;

    private static Sprite _roundedSprite;
    private static bool _roundedTried;

    public static MethodInfo RefreshMethod => _refreshMethod;
    public static MethodInfo UpdateMethod => _updateMethod;

    public static bool Bind(out string why)
    {
        _vlistType = AccessTools.TypeByName("StockMarket.VList");
        var uiType = AccessTools.TypeByName("StockMarket.Ui");
        var themeType = AccessTools.TypeByName("StockMarket.Theme");
        if (_vlistType == null || uiType == null || themeType == null)
        {
            why = "StockMarket VList/Ui/Theme types were not found.";
            return false;
        }

        _updateMethod = _vlistType.GetMethod("Update", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(Vector2), typeof(float) }, null);
        _refreshMethod = _vlistType.GetMethod("Refresh", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
        _recolorMethod = AccessTools.Method(_vlistType, "Recolor");
        _maxScrollGetter = AccessTools.PropertyGetter(_vlistType, "MaxScroll");
        _viewportField = AccessTools.Field(_vlistType, "Viewport");
        _rowHeightField = AccessTools.Field(_vlistType, "RowHeight");
        _countField = AccessTools.Field(_vlistType, "Count");
        _scrollField = AccessTools.Field(_vlistType, "Scroll");
        _hoveredField = AccessTools.Field(_vlistType, "Hovered");
        _uiContains = AccessTools.Method(uiType, "Contains", new[] { typeof(RectTransform), typeof(Vector2) });
        _uiToLocal = AccessTools.Method(uiType, "ToLocal", new[] { typeof(RectTransform), typeof(Vector2) });
        _whiteGetter = AccessTools.PropertyGetter(uiType, "White");
        _makeRounded = AccessTools.Method(uiType, "MakeRounded", new[] { typeof(int), typeof(int), typeof(int) });
        _accentField = themeType.GetField("Accent", BindingFlags.Public | BindingFlags.Static);

        if (_updateMethod == null || _refreshMethod == null || _recolorMethod == null || _maxScrollGetter == null
            || _viewportField == null || _rowHeightField == null || _countField == null || _scrollField == null || _hoveredField == null
            || _uiContains == null || _uiToLocal == null || _whiteGetter == null || _accentField == null)
        {
            why = "One or more StockMarket.VList/Ui/Theme members used by the scrollbar were renamed or removed.";
            return false;
        }

        why = null;
        return true;
    }

    private static Color AccentColor()
    {
        try
        {
            if (_accentField.GetValue(null) is Color c) return c;
        }
        catch { }
        return Color.white;
    }

    private static Sprite GetRoundedSprite()
    {
        if (_roundedTried) return _roundedSprite;
        _roundedTried = true;
        try
        {
            if (_makeRounded != null)
                _roundedSprite = _makeRounded.Invoke(null, new object[] { 16, 16, 4 }) as Sprite;
        }
        catch { _roundedSprite = null; }
        return _roundedSprite;
    }

    private static void SetThumbColor(BarState st, float alpha)
    {
        if (st?.ThumbImage == null) return;
        var a = AccentColor();
        st.ThumbImage.color = new Color(a.r, a.g, a.b, alpha);
    }

    private static void SetDragging(object vlist, bool dragging)
    {
        int id = RuntimeHelpers.GetHashCode(vlist);
        if (dragging) DraggingIds.Add(id);
        else DraggingIds.Remove(id);
        IsDraggingAny = DraggingIds.Count > 0;
    }

    private static BarState GetState(object vlist)
    {
        if (!States.TryGetValue(vlist, out var st))
        {
            st = new BarState();
            States.Add(vlist, st);
            TrackedLists.Add(new WeakReference<object>(vlist));
        }
        if (!st.BarBuilt) BuildBar(vlist, st);
        return st;
    }

    // Drops dead weak references and hides bars whose VList Viewport is inactive, so a bar cannot
    // linger as a ghost after a tab swaps between two lists (e.g. Trade Map vendor list <-> offers).
    private static void PruneInactiveTracks()
    {
        for (int i = TrackedLists.Count - 1; i >= 0; i--)
        {
            object vlist;
            if (!TrackedLists[i].TryGetTarget(out vlist) || vlist == null)
            {
                TrackedLists.RemoveAt(i);
                continue;
            }
            try
            {
                var viewport = _viewportField.GetValue(vlist) as RectTransform;
                if (viewport == null || !viewport.gameObject.activeInHierarchy)
                {
                    if (States.TryGetValue(vlist, out var st))
                    {
                        if (st.Dragging || st.TrackActive || (st.TrackGo != null && st.TrackGo.activeSelf))
                            HideTrack(vlist, st);
                    }
                }
            }
            catch { }
        }
    }

    private static void BuildBar(object vlist, BarState st)
    {
        var viewport = _viewportField.GetValue(vlist) as RectTransform;
        if (viewport == null) return;

        Sprite white = null;
        try { white = _whiteGetter.Invoke(null, null) as Sprite; } catch { }
        Sprite rounded = GetRoundedSprite();
        Sprite barSprite = rounded ?? white;
        Image.Type barType = rounded != null ? Image.Type.Sliced : Image.Type.Simple;
        Color accent = AccentColor();

        var parent = viewport.parent;
        if (parent == null) parent = viewport;

        var trackGo = new GameObject("UX_ScrollbarTrack");
        var trackRt = trackGo.AddComponent<RectTransform>();
        trackRt.SetParent(parent, false);
        trackRt.anchorMin = new Vector2(1f, viewport.anchorMin.y);
        trackRt.anchorMax = new Vector2(1f, viewport.anchorMax.y);
        trackRt.pivot = new Vector2(1f, 0.5f);
        trackRt.offsetMin = new Vector2(-11f, viewport.offsetMin.y + TrackVerticalMargin);
        trackRt.offsetMax = new Vector2(-1f, viewport.offsetMax.y - TrackVerticalMargin);
        var trackImg = trackGo.AddComponent<Image>();
        trackImg.sprite = barSprite;
        trackImg.type = barType;
        trackImg.raycastTarget = false;
        trackImg.color = new Color(accent.r, accent.g, accent.b, TrackAlpha);

        var thumbGo = new GameObject("UX_ScrollbarThumb");
        var thumbRt = thumbGo.AddComponent<RectTransform>();
        thumbRt.SetParent(trackRt, false);
        thumbRt.anchorMin = new Vector2(0f, 1f);
        thumbRt.anchorMax = new Vector2(1f, 1f);
        thumbRt.pivot = new Vector2(0.5f, 1f);
        thumbRt.anchoredPosition = new Vector2(0f, 0f);
        thumbRt.sizeDelta = new Vector2(-2f, 54f);
        var thumbImg = thumbGo.AddComponent<Image>();
        thumbImg.sprite = barSprite;
        thumbImg.type = barType;
        thumbImg.raycastTarget = false;
        thumbImg.color = new Color(accent.r, accent.g, accent.b, IdleAlpha);

        // Three tiny dark grip lines in the middle of the thumb so it reads as a draggable handle.
        float[] gripY = { 4f, 0f, -4f };
        for (int i = 0; i < gripY.Length; i++)
        {
            var gripGo = new GameObject("UX_Grip" + i);
            var gripRt = gripGo.AddComponent<RectTransform>();
            gripRt.SetParent(thumbRt, false);
            gripRt.anchorMin = new Vector2(0.5f, 0.5f);
            gripRt.anchorMax = new Vector2(0.5f, 0.5f);
            gripRt.pivot = new Vector2(0.5f, 0.5f);
            gripRt.sizeDelta = new Vector2(4f, GripHeight);
            gripRt.anchoredPosition = new Vector2(0f, gripY[i]);
            var gripImg = gripGo.AddComponent<Image>();
            gripImg.sprite = white;
            gripImg.type = Image.Type.Simple;
            gripImg.raycastTarget = false;
            gripImg.color = new Color(0f, 0f, 0f, GripAlpha);
            st.GripRts.Add(gripRt);
        }

        thumbGo.SetActive(false);
        trackGo.SetActive(false);
        PlaceAfterViewport(viewport, trackRt);

        st.TrackGo = trackGo;
        st.TrackRt = trackRt;
        st.ThumbRt = thumbRt;
        st.TrackImage = trackImg;
        st.ThumbImage = thumbImg;
        st.BarBuilt = true;
    }

    private static float GetMaxScroll(object vlist)
    {
        try { return Convert.ToSingle(_maxScrollGetter.Invoke(vlist, null)); }
        catch { return 0f; }
    }

    private static void HideTrack(object vlist, BarState st)
    {
        st.TrackActive = false;
        st.Dragging = false;
        SetDragging(vlist, false);
        if (st.TrackGo != null && st.TrackGo.activeSelf) st.TrackGo.SetActive(false);
    }

    private static void ApplyTrackLayout(RectTransform viewport, BarState st, out float barW)
    {
        var parent = viewport.parent;
        if (parent != null && st.TrackRt.parent != parent) st.TrackRt.SetParent(parent, false);

        float rightMargin = -viewport.offsetMax.x;
        st.TrackRt.anchorMin = new Vector2(1f, viewport.anchorMin.y);
        st.TrackRt.anchorMax = new Vector2(1f, viewport.anchorMax.y);
        st.TrackRt.pivot = new Vector2(1f, 0.5f);

        if (rightMargin >= 7f)
        {
            // Item drawer (8 px margin) and Trade Map lists (10 px margin): sit fully outside Viewport.
            barW = Mathf.Clamp(rightMargin - 1f, 6f, 8f);
            const float rightInset = 1f;
            st.TrackRt.offsetMin = new Vector2(-(barW + rightInset), viewport.offsetMin.y + TrackVerticalMargin);
            st.TrackRt.offsetMax = new Vector2(-rightInset, viewport.offsetMax.y - TrackVerticalMargin);
        }
        else
        {
            // Market table (no right margin; EVENT column has clearance): 10 px bar at the right edge.
            barW = 10f;
            st.TrackRt.offsetMin = new Vector2(-11f, viewport.offsetMin.y + TrackVerticalMargin);
            st.TrackRt.offsetMax = new Vector2(-1f, viewport.offsetMax.y - TrackVerticalMargin);
        }
        st.BarWidth = barW;

        // Sit immediately after Viewport (above the list content, below any later sibling panels
        // such as the item drawer) so a drawer always draws on top of the Market scrollbar.
        PlaceAfterViewport(viewport, st.TrackRt);
    }

    // Places the track immediately after Viewport among its siblings: above the Viewport (list
    // content) but below any later sibling panels (drawer, tooltip, etc.). SetSiblingIndex sets the
    // final index; when the track currently precedes the viewport, moving it to vpIdx lands it after
    // the viewport because the viewport shifts down by one.
    private static void PlaceAfterViewport(RectTransform viewport, RectTransform trackRt)
    {
        try
        {
            var p = trackRt.parent;
            if (p == null || viewport.parent != p) return;
            int vpIdx = viewport.GetSiblingIndex();
            int trIdx = trackRt.GetSiblingIndex();
            int target = trIdx < vpIdx ? vpIdx : vpIdx + 1;
            if (trIdx != target) trackRt.SetSiblingIndex(target);
        }
        catch { }
    }

    // True when a later sibling panel that owns an Image (for example the item drawer) covers the
    // pointer position, so the track must not steal hover/clicks from it.
    private static bool IsOccludedByLaterSibling(RectTransform trackRt, Vector2 mouse)
    {
        try
        {
            var p = trackRt?.parent;
            if (p == null) return false;
            int myIdx = trackRt.GetSiblingIndex();
            int n = p.childCount;
            for (int i = myIdx + 1; i < n; i++)
            {
                var sib = p.GetChild(i) as RectTransform;
                if (sib == null || !sib.gameObject.activeInHierarchy) continue;
                if (sib.GetComponent<Image>() == null) continue; // ignore non-panel overlays like emptyHint TMP_Text
                if ((bool)_uiContains.Invoke(null, new object[] { sib, mouse })) return true;
            }
        }
        catch { }
        return false;
    }

    private static void SyncThumb(object vlist, BarState st)
    {
        if (!st.BarBuilt || st.TrackGo == null || st.TrackRt == null || st.ThumbRt == null) return;
        var viewport = _viewportField.GetValue(vlist) as RectTransform;
        if (viewport == null) { HideTrack(vlist, st); return; }

        float maxScroll = GetMaxScroll(vlist);
        st.MaxScroll = maxScroll;
        float viewportH = viewport.rect.height;
        int count = Convert.ToInt32(_countField.GetValue(vlist));
        float rowHeight = Convert.ToSingle(_rowHeightField.GetValue(vlist));
        float totalHeight = count * rowHeight;

        if (maxScroll <= 0.5f || viewportH <= 1f || totalHeight <= 0f)
        {
            HideTrack(vlist, st);
            return;
        }

        ApplyTrackLayout(viewport, st, out float barW);
        if (!st.TrackGo.activeSelf) st.TrackGo.SetActive(true);
        if (!st.ThumbRt.gameObject.activeSelf) st.ThumbRt.gameObject.SetActive(true);

        float trackH = st.TrackRt.rect.height;
        if (trackH <= 1f) trackH = Mathf.Max(1f, viewportH - TrackVerticalMargin * 2f);
        float minThumbH = Mathf.Max(54f, rowHeight * 1.6f);
        float thumbH = Mathf.Clamp(trackH * (viewportH / totalHeight), Mathf.Min(minThumbH, trackH * 0.5f), trackH);
        float scroll = Convert.ToSingle(_scrollField.GetValue(vlist));
        float frac = maxScroll > 0f ? Mathf.Clamp01(scroll / maxScroll) : 0f;
        float travel = Mathf.Max(0f, trackH - thumbH);

        st.ThumbH = thumbH;
        st.Travel = travel;
        st.TrackActive = true;
        st.ThumbRt.sizeDelta = new Vector2(-2f, thumbH);
        st.ThumbRt.anchoredPosition = new Vector2(0f, -frac * travel);

        float gripW = Mathf.Max(MinGripWidth, barW - 4f);
        for (int i = 0; i < st.GripRts.Count; i++)
        {
            if (st.GripRts[i] != null) st.GripRts[i].sizeDelta = new Vector2(gripW, GripHeight);
        }
    }

    private static bool IsOverTrack(RectTransform trackRt, Vector2 mouse)
    {
        if (trackRt == null) return false;
        try
        {
            if ((bool)_uiContains.Invoke(null, new object[] { trackRt, mouse })) return true;
        }
        catch { }
        try
        {
            // Slight tolerance around the actual track rect only (never reaches into Viewport content).
            var local = (Vector2)_uiToLocal.Invoke(null, new object[] { trackRt, mouse });
            Rect r = trackRt.rect;
            if (local.x >= r.xMin - 2f && local.x <= r.xMax + 3f && local.y >= r.yMin && local.y <= r.yMax)
                return true;
        }
        catch { }
        return false;
    }

    private static void ApplyFromMouse(object vlist, BarState st, RectTransform viewport, Vector2 mouse, bool jumpToCenter)
    {
        if (st.Travel <= 0.01f || st.MaxScroll <= 0.5f) return;
        float localY = 0f;
        try
        {
            var local = (Vector2)_uiToLocal.Invoke(null, new object[] { st.TrackRt, mouse });
            localY = local.y;
        }
        catch { return; }
        float trackH = st.TrackRt.rect.height;
        if (trackH <= 1f) trackH = Mathf.Max(1f, viewport.rect.height - TrackVerticalMargin * 2f);
        // Track pivot is (1, 0.5): local y is +trackH/2 at the top and -trackH/2 at the bottom.
        float distFromTop = trackH * 0.5f - localY;
        float offset = jumpToCenter ? st.ThumbH * 0.5f : st.DragGrabOffsetY;
        float topFrom = Mathf.Clamp(distFromTop - offset, 0f, st.Travel);
        float frac = Mathf.Clamp01(topFrom / st.Travel);
        float newScroll = frac * st.MaxScroll;
        _scrollField.SetValue(vlist, newScroll);
        try { _refreshMethod.Invoke(vlist, null); } catch { }
        SyncThumb(vlist, st);
    }

    private static void Recolor(object vlist)
    {
        try { _recolorMethod.Invoke(vlist, null); } catch { }
    }

    // Postfix for StockMarket.VList.Refresh(): create the bar lazily and sync its geometry.
    public static void AfterRefresh(object __instance)
    {
        if (!Enabled || __instance == null) return;
        try
        {
            PruneInactiveTracks();
            var st = GetState(__instance);
            SyncThumb(__instance, st);
        }
        catch (Exception e) { Warn("Refresh postfix", e); }
    }

    // Postfix for StockMarket.VList.Update(Vector2, float): sync after the parent handled wheel scrolling.
    public static void AfterUpdate(object __instance)
    {
        if (!Enabled || __instance == null) return;
        try
        {
            var st = GetState(__instance);
            SyncThumb(__instance, st);
        }
        catch (Exception e) { Warn("Update postfix", e); }
    }

    // Prefix for StockMarket.VList.Update(Vector2 mouse, float wheel): scrollbar hit-test, drag, and
    // suppression of row hover / clicks while the pointer is on the bar.
    public static bool BeforeUpdate(object __instance, Vector2 mouse, float wheel, ref int __result)
    {
        if (!Enabled || __instance == null) return true;
        try
        {
            PruneInactiveTracks();
            var mouseDev = Mouse.current;
            if (mouseDev == null) return true;
            var viewport = _viewportField.GetValue(__instance) as RectTransform;
            var st = GetState(__instance);
            if (viewport == null || !viewport.gameObject.activeInHierarchy)
            {
                if (st.Dragging || st.TrackActive) { st.Dragging = false; SetDragging(__instance, false); }
                return true;
            }

            SyncThumb(__instance, st);
            bool pressed = mouseDev.leftButton.isPressed;
            if (!pressed && st.Dragging)
            {
                st.Dragging = false;
                SetDragging(__instance, false);
            }

            bool overTrack = st.TrackActive && IsOverTrack(st.TrackRt, mouse) && !IsOccludedByLaterSibling(st.TrackRt, mouse);
            if (overTrack && mouseDev.leftButton.wasPressedThisFrame)
            {
                Vector2 local = default;
                bool hasLocal = false;
                try
                {
                    local = (Vector2)_uiToLocal.Invoke(null, new object[] { st.TrackRt, mouse });
                    hasLocal = true;
                }
                catch { }
                if (hasLocal && st.Travel > 0.01f)
                {
                    float trackH = st.TrackRt.rect.height;
                    if (trackH <= 1f) trackH = Mathf.Max(1f, viewport.rect.height - TrackVerticalMargin * 2f);
                    float distFromTop = trackH * 0.5f - local.y;
                    float scroll = Convert.ToSingle(_scrollField.GetValue(__instance));
                    float frac = st.MaxScroll > 0f ? Mathf.Clamp01(scroll / st.MaxScroll) : 0f;
                    float topFrom = frac * st.Travel;
                    if (distFromTop >= topFrom && distFromTop <= topFrom + st.ThumbH)
                    {
                        // Grabbed the thumb: preserve the grab offset so it does not jump.
                        st.Dragging = true;
                        st.DragGrabOffsetY = distFromTop - topFrom;
                    }
                    else
                    {
                        // Clicked the track above/below the thumb: center the thumb there and start dragging.
                        st.Dragging = true;
                        st.DragGrabOffsetY = st.ThumbH * 0.5f;
                        ApplyFromMouse(__instance, st, viewport, mouse, jumpToCenter: true);
                    }
                }
            }

            if (st.Dragging)
                ApplyFromMouse(__instance, st, viewport, mouse, jumpToCenter: false);

            SetDragging(__instance, st.Dragging);
            SetThumbColor(st, st.Dragging ? DragAlpha : (overTrack ? HoverAlpha : IdleAlpha));

            if (st.Dragging || overTrack)
            {
                int hovered = Convert.ToInt32(_hoveredField.GetValue(__instance));
                if (hovered != -1)
                {
                    _hoveredField.SetValue(__instance, -1);
                    Recolor(__instance);
                }
                __result = -1;
                return false;
            }
            return true;
        }
        catch (Exception e)
        {
            Warn("Update prefix", e);
            return true;
        }
    }

    private static void Warn(string where, Exception e)
    {
        if (_warned) return;
        _warned = true;
        var msg = $"[ScrollbarFix] {where} failed: {e.GetBaseException().Message}";
        try { Log?.LogWarning(msg); } catch { }
        try { Debug.LogWarning(msg); } catch { }
    }
}
