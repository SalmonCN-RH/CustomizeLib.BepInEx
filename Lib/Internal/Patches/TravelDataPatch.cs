using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelData))]
    internal static class TravelDataPatch
    {
        [HarmonyPatch(nameof(TravelData.GetBuffLevel))]
        [HarmonyPrefix]
        internal static void PostGetBuffLevel(UltiBuff buff, ref int __result)
        {
            if (Variables.CustomBuffs.Value.TryGetValue((BuffType.UltimateBuff, buff), out var _))
                __result = DevTools.GetCustomBuffLevel(BuffType.UltimateBuff, buff);
        }
    }
}
