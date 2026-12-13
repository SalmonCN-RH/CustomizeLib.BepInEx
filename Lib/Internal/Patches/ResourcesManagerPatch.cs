using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RCustomPlantSkins = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomPlantSkins;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(ResourcesManager))]
    internal static class ResourcesManagerPatch
    {
        [HarmonyPatch(nameof(ResourcesManager.SetSkin))]
        [HarmonyPostfix]
        internal static void PostSetSkin(PlantType thePlantType, int index)
        {
            RCustomPlantSkins.UpdateIdx(thePlantType, index);
        }

        //[HarmonyPatch(nameof(ResourcesManager.SkinDicToList))]
        //[HarmonyPostfix]
        //internal static void PostSkinDicToList(ResourcesManager __instance, ref Il2CppSystem.Collections.Generic.List<PlantSkinData> __result)
        //{
        //    if (Variables.CustomPlantSkins.Value.Count == 0 || __result == null) return;

        //    foreach (var item in __result)
        //        if (item != null && RCustomPlantSkins.ToDicIdx(item.thePlantType, item.skinIndex) != -1)
        //            item.skinIndex = 0;
        //}
    }
}
