using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Mono.Cecil;
using Nivalis.Economy;
using Nivalis.InventorySystem;
using UnityEngine;
using TimedStock = Nivalis.Economy.EconomyManager.TimedStock;

namespace MapAndStockCompatPatch;

// 1.1.0 (2026-12-17): three independent, separately gated compatibility modules.
//  - ObjectTagCompatibility (M0, Update #10): redirects GameData.ItemInfo -> TagsOf when the parent
//    still calls ObjectTag.get_HashCode(), a method the game no longer has.
//  - TimedStockCompatibility (M1, Update #12): the parent's ApplyTimedStock calls the removed
//    TimedStock.GetPriceModifier(int). The calls from the parent's iterator MoveNext are redirected
//    to a replacement that keeps the original event labels but shows no price percentage.
//  - SupplyIconCompatibility (M2, Update #1x): the parent's Theme.Harvest -> HarvestSupply uses the
//    removed SupplyTrendWindow type. The call is redirected to a replacement that reads the same
//    sprites from MorningReportWindow when the game provides it.
// No module returns early on behalf of another; a NOT_NEEDED / UNSUPPORTED / FAILED decision in one
// module never prevents the others from being evaluated.
[BepInPlugin(Guid, Name, Version)]
[BepInDependency("nivalisnights.stockmarket", BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Nivalis Nights.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "wisdawn.nivalis.mapandstock.compat";
    public const string Name = "Map & Stock Compat Patch";
    public const string Version = "1.1.0";

    public override void Load()
    {
        // Development / isolation switches. Each module is applied only when the parent mod still
        // references the removed game member AND the game no longer provides it.
        var enableObjectTag = Config.Bind("Modules", "EnableObjectTagFix", true,
            "Apply the ObjectTag.get_HashCode workaround when the parent mod still needs it.").Value;
        var enableTimedStock = Config.Bind("Modules", "EnableTimedStockFix", true,
            "Apply the Update #12 TimedStock.GetPriceModifier workaround when the parent mod still needs it.").Value;
        var enableSupplyIcon = Config.Bind("Modules", "EnableSupplyIconFix", true,
            "Apply the SupplyTrendWindow -> MorningReportWindow icon workaround when the parent mod still needs it.").Value;

        var gameData = AccessTools.TypeByName("StockMarket.GameData");
        if (gameData == null)
        {
            Log.LogWarning("Map & Stock Compat Patch: StockMarket.GameData not found; no module evaluated.");
            return;
        }

        string asmPath = gameData.Assembly.Location;
        ParentInfo parent = null;
        string parentError = null;
        try
        {
            parent = InspectParent(asmPath);
        }
        catch (Exception e)
        {
            parentError = e.GetType().Name + ": " + e.Message;
            Log.LogWarning("Could not inspect StockMarket.dll with Mono.Cecil; parent-side checks unavailable. " + parentError);
        }

        string m0 = RunModule("ObjectTag", enableObjectTag, () => ObjectTagCompat.Apply(gameData, asmPath, Log));
        string m1 = RunModule("TimedStock", enableTimedStock, () => TimedStockCompat.Apply(gameData, parent, Log));
        string m2 = RunModule("SupplyIcon", enableSupplyIcon, () => SupplyIconCompat.Apply(gameData, parent, Log));

        Log.LogInfo($"Map & Stock Compat Patch {Version} loaded: ObjectTag={State(m0)}, TimedStock={State(m1)}, SupplyIcon={State(m2)}");
        if (parentError != null)
            Log.LogWarning("Parent assembly inspection failed: " + parentError);
    }

    private static string State(string result)
    {
        if (string.IsNullOrEmpty(result)) return "FAILED";
        int i = result.IndexOfAny(new[] { ' ', ':' });
        return i < 0 ? result : result.Substring(0, i);
    }

    private string RunModule(string id, bool enabled, Func<string> run)
    {
        if (!enabled)
        {
            Log.LogInfo($"[{id}] DISABLED (config switch is off).");
            return "DISABLED";
        }
        try
        {
            string result = run();
            Log.LogInfo($"[{id}] {result}");
            return result;
        }
        catch (Exception e)
        {
            Log.LogError($"[{id}] FAILED ({e.GetType().Name}: {e.Message})\n{e}");
            return "FAILED";
        }
    }

    // ---------------------------------------------------------------- parent inspection (Cecil)

    internal sealed class ParentInfo
    {
        public readonly List<string[]> ApplyTimedStockSites = new(); // [typeFullName (Cecil '/'), methodName]
        public int ApplyTimedStockCallCount;
        public bool UsesOldPriceModifier;
        public string HarvestCallerType;
        public string HarvestCallerMethod;
        public int HarvestSupplyCallCount;
        public bool UsesSupplyTrendWindow;
    }

    private static IEnumerable<TypeDefinition> AllTypes(ModuleDefinition module)
    {
        foreach (var t in module.Types)
        {
            yield return t;
            foreach (var n in Nested(t)) yield return n;
        }
    }

    private static IEnumerable<TypeDefinition> Nested(TypeDefinition t)
    {
        foreach (var n in t.NestedTypes)
        {
            yield return n;
            foreach (var nn in Nested(n)) yield return nn;
        }
    }

    private static ParentInfo InspectParent(string assemblyPath)
    {
        var info = new ParentInfo();
        using var asm = AssemblyDefinition.ReadAssembly(assemblyPath, new ReaderParameters { ReadWrite = false });
        var module = asm.MainModule;

        foreach (var tr in module.GetTypeReferences())
        {
            if (tr.Name == "SupplyTrendWindow") info.UsesSupplyTrendWindow = true;
        }

        foreach (var type in AllTypes(module))
        {
            foreach (var m in type.Methods)
            {
                if (!m.HasBody) continue;
                foreach (var ins in m.Body.Instructions)
                {
                    if (!(ins.Operand is MethodReference mr)) continue;
                    if (mr.Name == "GetPriceModifier" && mr.DeclaringType.Name == "TimedStock")
                        info.UsesOldPriceModifier = true;
                    if (mr.Name == "ApplyTimedStock" && mr.DeclaringType.Name == "GameData")
                    {
                        info.ApplyTimedStockCallCount++;
                        info.ApplyTimedStockSites.Add(new[] { type.FullName, m.Name });
                    }
                    if (mr.Name == "HarvestSupply" && mr.DeclaringType.Name == "Theme")
                    {
                        info.HarvestSupplyCallCount++;
                        info.HarvestCallerType = type.FullName;
                        info.HarvestCallerMethod = m.Name;
                    }
                    if (mr is Mono.Cecil.GenericInstanceMethod gim)
                    {
                        foreach (var ga in gim.GenericArguments)
                            if (ga.Name == "SupplyTrendWindow") info.UsesSupplyTrendWindow = true;
                    }
                }
            }
        }
        return info;
    }

    internal static Type ParentType(Assembly asm, string cecilTypeName)
        => asm.GetType(cecilTypeName.Replace('/', '+'));
}

internal static class GameApi
{
    public static Type EconomyManager => AccessTools.TypeByName("Nivalis.Economy.EconomyManager");
    public static Type TimedStock => EconomyManager?.GetNestedType("TimedStock", BindingFlags.Public | BindingFlags.NonPublic);
    public static Type Commodity => AccessTools.TypeByName("StockMarket.Commodity");
    public static Type Theme => AccessTools.TypeByName("StockMarket.Theme");
}

// ---------------------------------------------------------------- M0: ObjectTag.get_HashCode

internal static class ObjectTagCompat
{
    public static ManualLogSource Log;
    public static MethodInfo OriginalTagsOf;
    public static MethodInfo ReplacementTagsOf;
    public static FieldInfo TagNamesField;
    public static int ReplacedCallSites;

    public static string Apply(Type gameData, string asmPath, ManualLogSource log)
    {
        Log = log;
        var instanceId = AccessTools.PropertyGetter(AccessTools.TypeByName("Nivalis.InventorySystem.ObjectTag"), "InstanceID");
        if (instanceId == null)
            return "UNSUPPORTED (game has no ObjectTag.InstanceID getter)";
        if (!NeedsObjectTagPatch(asmPath))
            return "NOT_NEEDED (parent no longer references ObjectTag.get_HashCode)";

        var itemInfo = AccessTools.Method(gameData, "ItemInfo");
        var tagsOf = AccessTools.Method(gameData, "TagsOf");
        var tagNames = AccessTools.Field(gameData, "TagNames");
        if (itemInfo == null || tagsOf == null || tagNames == null)
            return "UNSUPPORTED (expected StockMarket.GameData members not found: ItemInfo/TagsOf/TagNames)";

        OriginalTagsOf = tagsOf;
        TagNamesField = tagNames;
        ReplacementTagsOf = AccessTools.Method(typeof(ObjectTagCompat), nameof(TagsOfReplacement));
        ReplacedCallSites = 0;
        new Harmony("wisdawn.nivalis.mapandstock.compat.objecttag").Patch(itemInfo, transpiler: new HarmonyMethod(typeof(ObjectTagCompat), nameof(RedirectTagsOfCall)));
        if (ReplacedCallSites == 0)
            return "FAILED (no GameData.TagsOf call site found in GameData.ItemInfo)";
        return $"APPLIED (redirected {ReplacedCallSites} GameData.TagsOf call site(s) to ObjectTag.InstanceID)";
    }

    private static bool NeedsObjectTagPatch(string assemblyPath)
    {
        if (string.IsNullOrEmpty(assemblyPath) || !File.Exists(assemblyPath))
            return true;
        try
        {
            using var asm = AssemblyDefinition.ReadAssembly(assemblyPath, new ReaderParameters { ReadWrite = false });
            var gd = asm.MainModule.GetType("StockMarket.GameData");
            if (gd == null) return false;
            foreach (var m in gd.Methods)
            {
                if (m.Name != "TagsOf" || !m.HasBody) continue;
                foreach (var ins in m.Body.Instructions)
                {
                    var op = ins.Operand?.ToString();
                    if (op != null && op.Contains("ObjectTag::get_HashCode", StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }
        catch (Exception e)
        {
            Log?.LogWarning("Could not inspect StockMarket.dll via Mono.Cecil; applying ObjectTag patch as fallback. " + e.Message);
            return true;
        }
    }

    public static IEnumerable<CodeInstruction> RedirectTagsOfCall(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var ins in instructions)
        {
            if ((ins.opcode == OpCodes.Call || ins.opcode == OpCodes.Callvirt) && Equals(ins.operand, OriginalTagsOf))
            {
                ReplacedCallSites++;
                var replacement = new CodeInstruction(OpCodes.Call, ReplacementTagsOf);
                replacement.labels.AddRange(ins.labels);
                replacement.blocks.AddRange(ins.blocks);
                yield return replacement;
                continue;
            }
            yield return ins;
        }
    }

    public static int[] TagsOfReplacement(ItemType item)
    {
        var ids = new List<int>();
        try
        {
            var tags = item?.tags;
            if (tags == null)
                return Array.Empty<int>();

            var tagNames = TagNamesField?.GetValue(null) as Dictionary<int, string>;
            int count = tags.Count;
            for (int i = 0; i < count; i++)
            {
                var tag = tags[i];
                if (tag == null) continue;

                int id = tag.InstanceID;
                if (ids.Contains(id)) continue;

                ids.Add(id);
                if (tagNames != null && !tagNames.ContainsKey(id))
                {
                    string displayName = null;
                    try { displayName = tag.DisplayName; } catch { }
                    tagNames[id] = displayName;
                }
            }
        }
        catch { }
        return ids.ToArray();
    }
}

// ---------------------------------------------------------------- M1: TimedStock.GetPriceModifier

internal static class TimedStockCompat
{
    public static MethodInfo OriginalApplyTimedStock;
    public static MethodInfo ReplacementApplyTimedStock;
    public static FieldInfo CommodityItemField;
    public static FieldInfo CommodityEventField;
    public static FieldInfo CommodityShortageField;
    public static FieldInfo CommodityAbundanceField;
    public static int ReplacedSites;
    public static int ExpectedSites;

    // Returns a status string: APPLIED / NOT_NEEDED / UNSUPPORTED / FAILED.
    public static string Apply(Type gameData, Plugin.ParentInfo parent, ManualLogSource log)
    {
        if (parent == null)
            return "UNSUPPORTED (parent assembly could not be inspected)";
        if (!parent.UsesOldPriceModifier)
            return "NOT_NEEDED (parent no longer calls TimedStock.GetPriceModifier)";

        var tsType = GameApi.TimedStock;
        if (tsType == null)
            return "UNSUPPORTED (game has no EconomyManager.TimedStock type)";
        if (tsType.GetMethod("GetPriceModifier", BindingFlags.Public | BindingFlags.Instance) != null
            || tsType.GetMethod("GetPriceModifier", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null) != null)
            return "NOT_NEEDED (game still provides TimedStock.GetPriceModifier)";

        if (parent.ApplyTimedStockCallCount == 0 || parent.ApplyTimedStockSites.Count == 0)
            return "UNSUPPORTED (no call sites of GameData.ApplyTimedStock found in parent)";

        // Replacement capabilities: public members the replacement reads/writes.
        var commodity = GameApi.Commodity;
        if (commodity == null)
            return "UNSUPPORTED (StockMarket.Commodity type not found)";
        CommodityItemField = commodity.GetField("Item", BindingFlags.Public | BindingFlags.Instance);
        CommodityEventField = commodity.GetField("Event", BindingFlags.Public | BindingFlags.Instance);
        CommodityShortageField = commodity.GetField("Shortage", BindingFlags.Public | BindingFlags.Instance);
        CommodityAbundanceField = commodity.GetField("Abundance", BindingFlags.Public | BindingFlags.Instance);
        if (CommodityItemField == null || CommodityEventField == null || CommodityShortageField == null || CommodityAbundanceField == null)
            return "UNSUPPORTED (StockMarket.Commodity Item/Event/Shortage/Abundance field not found)";
        if (tsType.GetMethod("IsAppliedTo", new[] { AccessTools.TypeByName("Nivalis.InventorySystem.ItemType") }) == null)
            return "UNSUPPORTED (TimedStock.IsAppliedTo(ItemType) not found)";
        if (tsType.GetProperty("firstDay", BindingFlags.Public | BindingFlags.Instance) == null
            || tsType.GetProperty("lastDay", BindingFlags.Public | BindingFlags.Instance) == null)
            return "UNSUPPORTED (TimedStock.firstDay/lastDay not found)";

        OriginalApplyTimedStock = AccessTools.Method(gameData, "ApplyTimedStock");
        ReplacementApplyTimedStock = AccessTools.Method(typeof(TimedStockCompat), nameof(ApplyTimedStockReplacement));
        if (OriginalApplyTimedStock == null || ReplacementApplyTimedStock == null)
            return "UNSUPPORTED (GameData.ApplyTimedStock not resolvable at runtime)";

        ReplacedSites = 0;
        ExpectedSites = parent.ApplyTimedStockCallCount;
        var harmony = new Harmony("wisdawn.nivalis.mapandstock.compat.timedstock");
        int patchedMethods = 0;
        // Distinct() on string[] compares references, so dedupe on a joined key instead. A method
        // with N call sites of ApplyTimedStock must be patched exactly once.
        var siteKeys = parent.ApplyTimedStockSites.Select(s => s[0] + "\u0001" + s[1]).Distinct().ToList();
        foreach (var key in siteKeys)
        {
            var parts = key.Split('\u0001');
            var site = new[] { parts[0], parts[1] };
            var type = Plugin.ParentType(gameData.Assembly, site[0]);
            var method = type?.GetMethod(site[1], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            if (method == null)
            {
                log.LogWarning($"[TimedStock] call-site method not found at runtime: {site[0]}::{site[1]}");
                continue;
            }
            harmony.Patch(method, transpiler: new HarmonyMethod(typeof(TimedStockCompat), nameof(RedirectApplyTimedStock)));
            patchedMethods++;
        }
        if (ReplacedSites == 0)
            return $"FAILED (no ApplyTimedStock call site was replaced; {patchedMethods} method(s) patched)";
        if (ReplacedSites != ExpectedSites)
            return $"APPLIED_PARTIAL (replaced {ReplacedSites} of {ExpectedSites} ApplyTimedStock call site(s))";
        return $"APPLIED (replaced {ReplacedSites} ApplyTimedStock call site(s) in {patchedMethods} parent method(s); labels without price percentages)";
    }

    public static IEnumerable<CodeInstruction> RedirectApplyTimedStock(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var ins in instructions)
        {
            if (ins.opcode == OpCodes.Call && Equals(ins.operand, OriginalApplyTimedStock))
            {
                ReplacedSites++;
                var replacement = new CodeInstruction(OpCodes.Call, ReplacementApplyTimedStock);
                replacement.labels.AddRange(ins.labels);
                replacement.blocks.AddRange(ins.blocks);
                yield return replacement;
                continue;
            }
            yield return ins;
        }
    }

    // Mirrors the original 1.3.0 ApplyTimedStock without the removed GetPriceModifier call.
    // Update #12 reworked timed-stock pricing (severity ramps), so no percentage is shown.
    // StockMarket.Commodity is internal in the parent assembly, so it arrives as object and its
    // four public fields are read/written through cached FieldInfo (Commodity is a plain managed
    // reference type; passing it where object is expected is a normal reference conversion).
    public static void ApplyTimedStockReplacement(object c, TimedStock ts, int day, bool isShortage)
    {
        if (c == null || ts == null) return;
        var item = (ItemType)CommodityItemField.GetValue(c);
        if (!ts.IsAppliedTo(item)) return;
        if (day < ts.firstDay || day > ts.lastDay) return;
        int daysLeft = ts.lastDay - day + 1;
        CommodityEventField.SetValue(c, (isShortage ? "Shortage" : "Surplus") + " \u00B7 " + daysLeft + " d left");
        if (isShortage) CommodityShortageField.SetValue(c, true);
        else CommodityAbundanceField.SetValue(c, true);
    }
}

// ---------------------------------------------------------------- M2: SupplyTrendWindow icons

internal static class SupplyIconCompat
{
    public static MethodInfo OriginalHarvestSupply;
    public static MethodInfo ReplacementHarvestSupply;
    public static FieldInfo ShortageIconField;
    public static FieldInfo AbundanceIconField;
    public static int ReplacedSites;
    public static int ExpectedSites;

    public static string Apply(Type gameData, Plugin.ParentInfo parent, ManualLogSource log)
    {
        if (parent == null)
            return "UNSUPPORTED (parent assembly could not be inspected)";
        if (!parent.UsesSupplyTrendWindow || parent.HarvestSupplyCallCount == 0)
            return "NOT_NEEDED (parent no longer references SupplyTrendWindow / Theme.HarvestSupply)";

        if (AccessTools.TypeByName("SupplyTrendWindow") != null)
            return "NOT_NEEDED (game still provides SupplyTrendWindow)";

        var newType = AccessTools.TypeByName("MorningReportWindow");
        if (newType == null)
            return "UNSUPPORTED (neither SupplyTrendWindow nor MorningReportWindow exists in game)";
        if (newType.GetProperty("shortageImage", BindingFlags.Public | BindingFlags.Instance) == null
            || newType.GetProperty("abundanceImage", BindingFlags.Public | BindingFlags.Instance) == null)
            return "UNSUPPORTED (MorningReportWindow.shortageImage/abundanceImage not found)";

        var theme = GameApi.Theme;
        ShortageIconField = theme?.GetField("ShortageIcon", BindingFlags.Public | BindingFlags.Static);
        AbundanceIconField = theme?.GetField("AbundanceIcon", BindingFlags.Public | BindingFlags.Static);
        if (ShortageIconField == null || AbundanceIconField == null)
            return "UNSUPPORTED (StockMarket.Theme.ShortageIcon/AbundanceIcon fields not found)";

        OriginalHarvestSupply = AccessTools.Method(theme, "HarvestSupply");
        ReplacementHarvestSupply = AccessTools.Method(typeof(SupplyIconCompat), nameof(HarvestSupplyReplacement));
        if (OriginalHarvestSupply == null || ReplacementHarvestSupply == null)
            return "UNSUPPORTED (Theme.HarvestSupply not resolvable at runtime)";

        var callerType = Plugin.ParentType(gameData.Assembly, parent.HarvestCallerType);
        var caller = callerType?.GetMethod(parent.HarvestCallerMethod, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
        if (caller == null)
            return $"UNSUPPORTED (caller method {parent.HarvestCallerType}::{parent.HarvestCallerMethod} not found at runtime)";

        ReplacedSites = 0;
        ExpectedSites = parent.HarvestSupplyCallCount;
        new Harmony("wisdawn.nivalis.mapandstock.compat.supplyicon").Patch(caller, transpiler: new HarmonyMethod(typeof(SupplyIconCompat), nameof(RedirectHarvestSupply)));
        if (ReplacedSites == 0)
            return "FAILED (no HarvestSupply call site was replaced)";
        if (ReplacedSites != ExpectedSites)
            return $"APPLIED_PARTIAL (replaced {ReplacedSites} of {ExpectedSites} HarvestSupply call site(s))";
        return $"APPLIED (replaced {ReplacedSites} HarvestSupply call site(s); icons from MorningReportWindow when available)";
    }

    public static IEnumerable<CodeInstruction> RedirectHarvestSupply(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var ins in instructions)
        {
            if (ins.opcode == OpCodes.Call && Equals(ins.operand, OriginalHarvestSupply))
            {
                ReplacedSites++;
                var replacement = new CodeInstruction(OpCodes.Call, ReplacementHarvestSupply);
                replacement.labels.AddRange(ins.labels);
                replacement.blocks.AddRange(ins.blocks);
                yield return replacement;
                continue;
            }
            yield return ins;
        }
    }

    // Replacement for Theme.HarvestSupply(StringBuilder log). Only reaches JIT when the gate above
    // ran, i.e. when MorningReportWindow exists in the running game build.
    public static void HarvestSupplyReplacement(StringBuilder log)
    {
        try
        {
            MorningReportWindow found = null;
            var all = Resources.FindObjectsOfTypeAll<MorningReportWindow>();
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    var w = all[i];
                    if (w == null) continue;
                    var go = w.gameObject;
                    if (go == null) continue;
                    if (!go.scene.IsValid()) continue;
                    found = w;
                    break;
                }
            }
            if (found == null)
            {
                log?.AppendLine("SupplyTrendWindow not found (MorningReportWindow replacement: no instantiated window)");
                return;
            }
            var shortageImg = found.shortageImage;
            if (shortageImg != null)
            {
                var spr = shortageImg.sprite;
                if (spr != null) ShortageIconField?.SetValue(null, spr);
            }
            var abundanceImg = found.abundanceImage;
            if (abundanceImg != null)
            {
                var spr = abundanceImg.sprite;
                if (spr != null) AbundanceIconField?.SetValue(null, spr);
            }
            var sName = (ShortageIconField?.GetValue(null) as UnityEngine.Object)?.name ?? "null";
            var aName = (AbundanceIconField?.GetValue(null) as UnityEngine.Object)?.name ?? "null";
            log?.AppendLine($"== Supply shortage={sName} abundance={aName}");
        }
        catch (Exception e)
        {
            log?.AppendLine("Supply icon harvest failed: " + e.GetType().Name + ": " + e.Message);
        }
    }
}
