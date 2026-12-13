using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelBuffOptionButton))]
    internal static class TravelBuffOptionButtonPatch
    {
        [HarmonyPatch(nameof(TravelBuffOptionButton.SetPlant), [])]
        [HarmonyPostfix]
        internal static void SetPlant(TravelBuffOptionButton __instance)
        {
            if (!RCustomBuffs.ObjToBuff(__instance.buff, out var data)) return;
            if (__instance.show != null) UnityObject.Destroy(__instance.show);
            if (data.Icon.TryGetPlantIcon(out var p)) __instance.SetPlant(p);
            else if (data.Icon.TryGetZombieIcon(out var z)) __instance.SetZombie(z);
            __instance.SetBackground(data.BuffBg.GetOptionBgType());
        }
    }
}
