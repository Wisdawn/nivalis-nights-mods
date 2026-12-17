using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MapAndStockUX;

/// <summary>
/// Hover-intent wrapper for StockMarket.Tooltip.Show / Hide: dwell delay with movement reset,
/// suppression while scrolling/dragging (and right after a click), and an instant preview
/// modifier key (Shift default). All parent access is reflection-based.
/// </summary>
internal static class TooltipUX
{
    public static ManualLogSource Log;
    public static bool Enabled;
    public static int HoverDelayMs = 350;
    public static bool HideWhileScrolling = true;

    private enum InstantKey { Shift, Alt, None }

    private static InstantKey _instantKey = InstantKey.Shift;

    private static MethodInfo _showMethod;
    private static MethodInfo _hideMethod;
    private static bool _warned;

    private static string _candidateRich;
    private static Vector2 _anchorMouse;
    private static float _dwellStart;
    private static float _suppressUntil;
    private static bool _isVisible;
    private static bool _suppressing;
    private static int _lastShowFrame;

    public static MethodInfo ShowMethod => _showMethod;
    public static MethodInfo HideMethod => _hideMethod;

    public static void SetInstantKey(string raw)
    {
        var s = (raw ?? "").Trim();
        if (string.Equals(s, "Shift", StringComparison.OrdinalIgnoreCase)) _instantKey = InstantKey.Shift;
        else if (string.Equals(s, "Alt", StringComparison.OrdinalIgnoreCase)) _instantKey = InstantKey.Alt;
        else if (string.Equals(s, "None", StringComparison.OrdinalIgnoreCase)) _instantKey = InstantKey.None;
        else
        {
            _instantKey = InstantKey.Shift;
            Log?.LogWarning($"[TooltipUX] Invalid InstantPreviewKey '{raw}'; falling back to Shift.");
        }
    }

    public static bool Bind(out string why)
    {
        var tooltipType = AccessTools.TypeByName("StockMarket.Tooltip");
        if (tooltipType == null)
        {
            why = "StockMarket.Tooltip type was not found.";
            return false;
        }
        _showMethod = tooltipType.GetMethod("Show", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(string), typeof(Vector2), typeof(int[]) }, null);
        _hideMethod = tooltipType.GetMethod("Hide", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
        if (_showMethod == null || _hideMethod == null)
        {
            why = "Tooltip.Show(string, Vector2, int[]) or Tooltip.Hide() was renamed or removed.";
            return false;
        }
        why = null;
        return true;
    }

    private static bool IsInstantHeld()
    {
        try
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            if (_instantKey == InstantKey.Shift)
                return (kb.leftShiftKey != null && kb.leftShiftKey.isPressed) || (kb.rightShiftKey != null && kb.rightShiftKey.isPressed);
            if (_instantKey == InstantKey.Alt)
                return (kb.leftAltKey != null && kb.leftAltKey.isPressed) || (kb.rightAltKey != null && kb.rightAltKey.isPressed);
            return false;
        }
        catch { return false; }
    }

    private static void SuppressHide(object tooltip)
    {
        _suppressing = true;
        try { _hideMethod.Invoke(tooltip, null); }
        catch { }
        finally { _suppressing = false; }
    }

    // Prefix for StockMarket.Tooltip.Show(string rich, Vector2 screen, int[] chartValues).
    public static bool BeforeShow(object __instance, string rich, Vector2 screen)
    {
        if (!Enabled || __instance == null) return true;
        try
        {
            float now = Time.unscaledTime;
            var mouseDev = Mouse.current;
            bool instantHeld = IsInstantHeld();

            bool scrolled = false;
            if (HideWhileScrolling)
            {
                if (ScrollbarFix.IsDraggingAny) scrolled = true;
                else if (mouseDev != null)
                {
                    var scroll = mouseDev.scroll.ReadValue();
                    if (Mathf.Abs(scroll.y) > 0.01f) scrolled = true;
                }
            }
            bool clicked = mouseDev != null && mouseDev.leftButton.wasPressedThisFrame;

            if (scrolled || clicked)
            {
                _suppressUntil = now + 0.28f;
                _isVisible = false;
                _dwellStart = now;
                _anchorMouse = screen;
                SuppressHide(__instance);
                return false;
            }

            if (instantHeld)
            {
                _candidateRich = rich;
                _isVisible = true;
                _anchorMouse = screen;
                _lastShowFrame = Time.frameCount;
                return true;
            }

            if (now < _suppressUntil)
            {
                SuppressHide(__instance);
                return false;
            }

            if (!string.Equals(rich, _candidateRich, StringComparison.Ordinal))
            {
                _candidateRich = rich;
                _anchorMouse = screen;
                _dwellStart = now;
                _isVisible = false;
            }

            if (!_isVisible)
            {
                if ((screen - _anchorMouse).sqrMagnitude > 36f)
                {
                    _anchorMouse = screen;
                    _dwellStart = now;
                }
                if ((now - _dwellStart) * 1000f < HoverDelayMs)
                {
                    SuppressHide(__instance);
                    return false;
                }
                _isVisible = true;
            }

            _anchorMouse = screen;
            _lastShowFrame = Time.frameCount;
            return true;
        }
        catch (Exception e)
        {
            Warn("Show prefix", e);
            return true;
        }
    }

    // Postfix for StockMarket.Tooltip.Hide(). External hides reset the state; our own suppression calls are ignored.
    public static void AfterHide()
    {
        if (_suppressing) return;
        _isVisible = false;
        _candidateRich = null;
    }

    private static void Warn(string where, Exception e)
    {
        if (_warned) return;
        _warned = true;
        var msg = $"[TooltipUX] {where} failed: {e.GetBaseException().Message}";
        try { Log?.LogWarning(msg); } catch { }
        try { Debug.LogWarning(msg); } catch { }
    }
}
