using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(Board))]
    internal static class BoardPatch
    {
        [HarmonyPatch(nameof(Board.Awake))]
        [HarmonyPostfix]
        public static void PostAwake(Board __instance)
        {
            __instance.StartCoroutine(RCustomBuffs.SyncListAndLevel().Il2Cpp());
        }

        [HarmonyPatch(nameof(Board.Die))]
        [HarmonyPrefix]
        public static void PreDie()
        {
            Variables.Runtime.CustomBuffLevels.Value.Clear();
        }
    }
}
