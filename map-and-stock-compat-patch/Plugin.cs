using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Mono.Cecil;
using Nivalis.InventorySystem;

namespace MapAndStockCompatPatch;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency("nivalisnights.stockmarket", BepInDependency.DependencyFlags.HardDependency)]
[BepInProcess("Nivalis Nights.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "wisdawn.nivalis.mapandstock.compat";
    public const string Name = "Map & Stock Compat Patch";
    public const string Version = "1.0.0";

    public override void Load()
    {
        TagFix.Log = Log;

        var gameData = AccessTools.TypeByName("StockMarket.GameData");
        if (gameData == null)
        {
            Log.LogWarning("StockMarket.GameData not found; patch skipped.");
            return;
        }

        if (!NeedsObjectTagPatch(gameData.Assembly.Location))
        {
            Log.LogInfo("Map & Stock no longer references ObjectTag.get_HashCode(); compatibility patch not needed and skipped.");
            return;
        }

        var itemInfo = AccessTools.Method(gameData, "ItemInfo");
        var tagsOf = AccessTools.Method(gameData, "TagsOf");
        var tagNames = AccessTools.Field(gameData, "TagNames");
        if (itemInfo == null || tagsOf == null || tagNames == null)
        {
            Log.LogWarning("Expected StockMarket.GameData members not found; patch skipped.");
            return;
        }

        TagFix.OriginalTagsOf = tagsOf;
        TagFix.TagNamesField = tagNames;
        TagFix.ReplacementTagsOf = AccessTools.Method(typeof(TagFix), nameof(TagFix.TagsOfReplacement));
        TagFix.ReplacedCallSites = 0;

        var harmony = new Harmony(Guid);
        harmony.Patch(itemInfo, transpiler: new HarmonyMethod(typeof(TagFix), nameof(TagFix.RedirectTagsOfCall)));

        if (TagFix.ReplacedCallSites > 0)
            Log.LogInfo($"Map & Stock Compat Patch {Version} loaded (redirected {TagFix.ReplacedCallSites} GameData.TagsOf call site(s) to ObjectTag.InstanceID).");
        else
            Log.LogWarning("Map & Stock Compat Patch loaded, but no GameData.TagsOf call site was found in GameData.ItemInfo.");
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
            TagFix.Log?.LogWarning("Could not inspect StockMarket.dll via Mono.Cecil; applying patch as fallback. " + e.Message);
            return true;
        }
    }
}

internal static class TagFix
{
    public static ManualLogSource Log;
    public static MethodInfo OriginalTagsOf;
    public static MethodInfo ReplacementTagsOf;
    public static FieldInfo TagNamesField;
    public static int ReplacedCallSites;

    public static IEnumerable<CodeInstruction> RedirectTagsOfCall(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var ins in instructions)
        {
            if ((ins.opcode == OpCodes.Call || ins.opcode == OpCodes.Callvirt)
                && Equals(ins.operand, OriginalTagsOf))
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
