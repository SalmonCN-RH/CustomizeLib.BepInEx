using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using RCustomPlantSkins = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomPlantSkins;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(ResourcesManager))]
    internal static class ResourcesManagerPatch
    {
        [HarmonyPatch(nameof(ResourcesManager.SetSkin))]
        [HarmonyPrefix]
        internal static void PreSetSkin(ResourcesManager __instance, PlantType thePlantType, ref int __state)
        {
            __state = -1;

            if (__instance == null)
                return;

            if (__instance.plantPrefabs == null
                || !__instance.plantPrefabs.TryGetValue(thePlantType, out var gameObject)
                || gameObject == null)
                return;

            if (__instance._plantPrefabs == null
                || !__instance._plantPrefabs.TryGetValue(thePlantType, out var list)
                || list == null)
                return;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == gameObject)
                {
                    __state = i;
                    return;
                }
            }
        }

        [HarmonyPatch(nameof(ResourcesManager.SetSkin))]
        [HarmonyPostfix]
        internal static void PostSetSkin(PlantType thePlantType, int index, int __state)
        {
            RCustomPlantSkins.UpdateIdx(thePlantType, index);
            RCustomPlantSkins.OnSkinChanged(thePlantType, __state, index);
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
