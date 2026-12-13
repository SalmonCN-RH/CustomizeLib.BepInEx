using HarmonyLib;
using UnityEngine;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelMgr))]
    internal static class TravelMgrPatch
    {
        [HarmonyPatch(nameof(TravelMgr.GetText))]
        [HarmonyPrefix]
        internal static bool PreGetText(Il2CppSystem.Object buff, ref string __result)
        {
            if (RCustomBuffs.ObjToBuff(buff, out var cb)) { __result = cb.Desc; return false; }
            return true;
        }

        [HarmonyPatch(nameof(TravelMgr.GetPlantTypeByAdvBuff))]
        [HarmonyPrefix]
        internal static bool PreGetPlantTypeByAdvBuff(Il2CppSystem.Object buff, ref PlantType __result)
        {
            if (RCustomBuffs.ObjToBuff(buff, out var cb) && cb.Icon.TryGetPlantIcon(out var plant))
                { __result = plant; return false; }
            return true;
        }

        [HarmonyPatch(nameof(TravelMgr.GetInvestLevel))]
        [HarmonyPrefix]
        internal static bool PreGetInvestLevel(InvestBuff investBuff, ref int __result)
        {
            if (Variables.CustomBuffs.Value.TryGetValue((BuffType.InvestmentBuff, investBuff), out var cb))
                { __result = Mathf.Max(1, cb.MaxLevel); return false; }
            return true;
        }

        [HarmonyPatch(nameof(TravelMgr.GetAdvancedBuffPool))]
        [HarmonyPostfix]
        internal static void PostGetAdvancedBuffPool(ref Il2CppSystem.Collections.Generic.List<AdvBuff> __result) =>
            RCustomBuffs.ModifyPool(__result, BuffType.AdvancedBuff, id => (AdvBuff)id, v => v);

        [HarmonyPatch(nameof(TravelMgr.GetUltiBuffPool))]
        [HarmonyPostfix]
        internal static void PostGetUltiBuffPool(ref Il2CppSystem.Collections.Generic.List<UltiBuff> __result) =>
            RCustomBuffs.ModifyPool(__result, BuffType.UltimateBuff, id => (UltiBuff)id, v => v);

        [HarmonyPatch(nameof(TravelMgr.GetDebuffPool))]
        [HarmonyPostfix]
        internal static void PostGetDebuffPool(ref Il2CppSystem.Collections.Generic.List<TravelDebuff> __result) =>
            RCustomBuffs.ModifyPool(__result, BuffType.Debuff, id => (TravelDebuff)id, v => v);

        [HarmonyPatch(nameof(TravelMgr.GetUnlocksPool))]
        [HarmonyPostfix]
        internal static void PostGetUnlocksPool(ref Il2CppSystem.Collections.Generic.List<TravelUnlocks> __result) =>
            RCustomBuffs.ModifyPool(__result, BuffType.UnlockPlant, id => (TravelUnlocks)id, v => v);
    }
}
