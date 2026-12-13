using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(SaveMgr))]
    internal static class SaveMgrPatch
    {
        internal static int RealID { get; set; } = 0;

        [HarmonyPatch(nameof(SaveMgr.SaveBoard))]
        [HarmonyPostfix]
        internal static void PostSaveBoard(int level, int id) => RCustomBuffs.FileProcess(level, id, true);

        [HarmonyPatch(nameof(SaveMgr.LoadBoard))]
        [HarmonyPostfix]
        internal static void PostLoadBoard(int level) => RCustomBuffs.FileProcess(level, RealID, false);
    }
}
