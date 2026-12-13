using CustomizeLib.BepInEx;
using Cysharp.Threading.Tasks;
using UnityEngine;

[assembly: CuLibLoad]

namespace Salmon.BepInEx
{
    public class Core : ILoadTask
    {
        [ModBuff]
        public static CustomBuff ModBuff => new()
        {
            BuffBg = CustomBuff.Background.Day,
            BuffType = BuffType.AdvancedBuff,
            Cost = () => 5000,
            Desc = "Test desc",
            Icon = PlantType.Peashooter,
            Id = 1145141,
            Unlock = () => true,
            MaxLevel = 3
        };

        [ModPlant(typeof(Plant))]
        public static (CustomPlantData, CustomPlantAlmanac?) ModPlant => (
            new()
            {
                Sun = 127,
                AttackDamage = 0,
                AttackInterval = 0f,
                CD = 0f,
                Fusions = [(PlantType.Peashooter, PlantType.GatlingPea)],
                Id = 1905,
                MaxHealth = 2147483647,
                Prefab = Utils.AssetBundle.GetAssetBundle("salmon").GetAsset<GameObject>("SalmonPrefab"),
                Preview = Utils.AssetBundle.GetAssetBundle("salmon").GetAsset<GameObject>("SalmonPreview")
            },
            new(1905, "", "", "", "鲑鱼"));
        [ModPlantSkin]
        public static CustomPlantSkinData Skin = new()
        {
            Id = PlantType.Peashooter,
            Prefab = Utils.AssetBundle.GetAssetBundle("salmon").GetAsset<GameObject>("SalmonPrefab"),
            Preview = Utils.AssetBundle.GetAssetBundle("salmon").GetAsset<GameObject>("SalmonPreview")
        };

        public async void OnLoad()
        {
            while (true)
            {
                if (Input.GetKeyDown(KeyCode.K))
                Debug.Log($"{DevTools.GetCustomBuffLevel(BuffType.AdvancedBuff, 1145141)} {Lawnf.TravelAdvanced((AdvBuff)1145141)}");
                await UniTask.Delay(1, true, cancellationToken: Il2CppSystem.Threading.CancellationToken.None);
            }
        }
    }
}
