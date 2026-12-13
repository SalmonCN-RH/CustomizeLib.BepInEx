using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(SeedLibrary))]
    internal static class SeedLibraryPatch
    {
        [HarmonyPatch(nameof(SeedLibrary.Start))]
        [HarmonyPostfix]
        internal static void PostStart(SeedLibrary __instance)
        {
            Action<CardUI> action = (card) =>
            {
                var data = PlantDataManager.GetPlantData(card.thePlantType);
                card.theSeedCost = data.cost;
                card.fullCD = data.cd;
            };
            var list = new Il2CppSystem.Collections.Generic.List<PlantType>();
            foreach (var pt in GameAPP.resourcesManager.allPlants)
                if (!Enum.IsDefined(pt)) list.Add(pt);
            __instance.CreateNewTypeofCards("CustomPlants", list, action, true, "Mod植物");
        }
    }
}
