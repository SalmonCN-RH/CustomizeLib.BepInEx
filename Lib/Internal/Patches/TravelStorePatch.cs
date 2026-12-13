using HarmonyLib;
using Il2CppInterop.Runtime.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelStore))]
    internal static class TravelStorePatch
    {
        [HarmonyPatch(nameof(TravelStore.GetBaseCost))]
        [HarmonyPrefix]
        internal static bool PreGetBaseCost(Il2CppSystem.Object buff, ref int __result)
        {
            if (RCustomBuffs.ObjToBuff(buff, out var data)) { __result = data.Cost(); return false; }
            return true;
        }
    }
}
