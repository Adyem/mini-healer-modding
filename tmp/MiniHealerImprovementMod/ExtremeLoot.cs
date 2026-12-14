using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace MiniHealerImprovementMod
{
    [HarmonyPatch]
    internal static class ExtremeLoot
    {
        private const string Choir = AegisChoirMod.AegisChoirKey;
        private const string Resonance = ResonanceScepterMod.ResonanceScepterKey;
        private const string Carapace = StormheartCarapaceMod.StormheartCarapaceKey;
        private const string Quill = MeteorQuillMod.MeteorQuillKey;
        internal static readonly Dictionary<int, string[]> Pools = new Dictionary<int, string[]>
        {
            [1] = new[] { Choir, ShamanGear.Shield },
            [2] = new[] { Carapace, ShamanGear.Reed + ShamanGear.Divine },
            [3] = new[] { Resonance, ShamanGear.Ring },
            [4] = new[] { ShamanGear.Bell + ShamanGear.Divine, ShamanGear.Wand },
            [5] = new[] { Quill, ShamanGear.Foam + ShamanGear.Divine },
            [6] = new[] { ShamanGear.Delta + ShamanGear.Divine, Choir },
            [7] = new[] { ShamanGear.Amulet, ShamanGear.Helm },
            [8] = new[] { ShamanGear.Chest, Resonance },
            [9] = new[] { Carapace, ShamanGear.Wand },
            [10] = new[] { ShamanGear.Ring, Quill },
            [11] = new[] { ShamanGear.Shield, ShamanGear.Gloves },
            [12] = new[] { ShamanGear.Chest, ShamanGear.Staff },
            [13] = new[] { ShamanGear.Helm, Quill },
            [14] = new[] { ShamanGear.Gloves, ShamanGear.Amulet },
            [15] = new[] { ShamanGear.Staff, Resonance }
        };

        internal static int Shards(int id) => 1 + (id - 1) / 5;

        internal static List<string> Reward(int id, int choice, System.Action<OtherGameDataController.MaterialAcquiredData> grant)
        {
            var key = Pools[id][choice];
            grant(new OtherGameDataController.MaterialAcquiredData(ShamanGear.Material, Shards(id)));
            return new List<string> { key };
        }

        // Only substitute the list on the UI evaluation stack, never write to LevelDifficultyData.
        [HarmonyTranspiler, HarmonyPatch(typeof(LevelDescriptionModalController), "updateLootView")]
        private static IEnumerable<CodeInstruction> Preview(IEnumerable<CodeInstruction> instructions)
        {
            var field = AccessTools.Field(typeof(LevelDifficultyData), "Loot");
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.LoadsField(field))
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ExtremeLoot), nameof(VisibleLoot)));
            }
        }

        internal static List<string> VisibleLoot(List<string> original) => ExtremeMode.Preview
            ? new List<string>(Pools[LevelDataController.LDM.CurrentLevel.Id]) : original;

        [HarmonyPostfix, HarmonyPatch(typeof(LevelDescriptionModalController), "displayArtifactOverView")]
        private static void Chance(LevelDescriptionModalController __instance)
        {
            if (!ExtremeMode.Preview) return;
            var count = Shards(LevelDataController.LDM.CurrentLevel.Id);
            __instance.LootDropChanceText.text = $"50%   /   +{count} Greater Alchemy Shard" + (count > 1 ? "s" : "");
        }

        // Victory runs after stopAllActions, so use the armed selection, not the combat timer.
        [HarmonyPrefix, HarmonyPatch(typeof(BattleManager), "determineArtifactLoot")]
        private static bool Roll(BattleManager __instance, ref List<string> __result)
        {
            if (ExtremeMode.ForBattle(__instance) == null) return true;
            var id = LevelDataController.LDM.CurrentLevel.Id;
            var pool = Pools[id];
            __result = Reward(id, UnityEngine.Random.Range(0, pool.Length), OtherGameDataController.AddMatToMaterialAcquired);
            return false;
        }
    }
}
