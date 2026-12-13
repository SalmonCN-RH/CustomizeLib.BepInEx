using HarmonyLib;
using Il2CppInterop.Runtime.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelStoreWindow))]
    internal static class TravelStoreWindowPatch
    {
        [HarmonyPatch(nameof(TravelStoreWindow.SetType))]
        [HarmonyPostfix]
        internal static void PostSetType(TravelStoreWindow __instance, Il2CppSystem.Object buff)
        {
            if (!RCustomBuffs.ObjToBuff(buff, out var data)) return;
            if (data.Icon.TryGetPlantIcon(out var p)) __instance.SetPlant(p);
            else if (data.Icon.TryGetZombieIcon(out var z)) __instance.SetZombie(z);
            __instance.SetBackground(data.BuffBg.GetStoreBgType());
        }
    }
}
