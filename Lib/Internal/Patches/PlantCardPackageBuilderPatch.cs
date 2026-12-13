using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(PlantCardPackageBuilder))]
    internal static class PlantCardPackageBuilderPatch
    {
        [HarmonyPatch(nameof(PlantCardPackageBuilder.Start))]
        [HarmonyPostfix]
        internal static void PostStart(PlantCardPackageBuilder __instance)
        {
            var list = new Il2CppSystem.Collections.Generic.List<PlantType>();
            foreach (var pt in GameAPP.resourcesManager.allPlants)
                if (!Enum.IsDefined(pt)) list.Add(pt);
            __instance.RegisterGroup("Mod植物", list);
        }
    }
}
