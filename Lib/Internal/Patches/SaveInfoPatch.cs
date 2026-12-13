using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

using RCustomPlantSkins = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomPlantSkins;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(SaveInfo))]
    internal static class SaveInfoPatch
    {
        //[HarmonyPatch(nameof(SaveInfo.LoadPlayerData))]
        //[HarmonyPrefix]
        //public static void PreLoadPlayerData()
        //{
        //    foreach (var pt in Variables.CustomPlantSkins.Value.Keys)
        //        if (RCustomPlantSkins.ToDicIdx(pt, GameAPP.resourcesManager.GetSkin(pt)) != -1)
        //            GameAPP.resourcesManager.SetSkin(pt, 0);
        //}

        //[HarmonyPatch(nameof(SaveInfo.LoadPlayerData))]
        //[HarmonyPostfix]
        //public static void PostLoadPlayerData(SaveInfo __instance)
        //{
        //    var dic = new Dictionary<int, int>();
        //    string path = Path.Combine(Path.GetDirectoryName(__instance.FilePath)!, "CustomSkinDatas.json");
        //    if (File.Exists(path))
        //        dic = JsonSerializer.Deserialize<Dictionary<int, int>>(File.ReadAllText(path)) ?? [];

        //    foreach (var pt in Variables.CustomPlantSkins.Value.Keys)
        //    {
        //        if (!dic.TryGetValue((int)pt, out int idx) || !Variables.CustomPlantSkins.Value.TryGetValue(pt, out var lst) || idx == -1 || idx > lst.Count)
        //            continue;
        //        dic.Remove((int)pt);
        //        GameAPP.resourcesManager.SetSkin(pt, lst[idx].idx);
        //    }
        //}

        //[HarmonyPatch(nameof(SaveInfo.SavePlayerData))]
        //[HarmonyPostfix]
        //public static void PostSavePlayerData(SaveInfo __instance)
        //{
        //    var dic = new Dictionary<int, int>();
        //    foreach (var plant in Variables.CustomPlantSkins.Value.Keys)
        //    {
        //        int idx = RCustomPlantSkins.ToDicIdx(plant, GameAPP.resourcesManager.GetSkin(plant));
        //        if (idx != -1)
        //            dic[(int)plant] = idx;
        //    }
        //    string path = Path.Combine(Path.GetDirectoryName(__instance.FilePath)!, "CustomSkinDatas.json");
        //    if (dic.Count == 0) return;


        //    File.WriteAllText(path, JsonSerializer.Serialize(dic));
        //}
    }
}
