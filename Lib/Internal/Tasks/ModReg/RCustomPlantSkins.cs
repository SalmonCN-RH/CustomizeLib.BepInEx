using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomPlantSkins : IRegister
    {
        public readonly int GetOrder() => CuLibPriority.Late;
        internal static List<CustomPlantSkinData> RegList { get; set; } = [];

        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.LateRegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModPlantSkin), (type, i) =>
                {
                    var data = IModData.GetData<CustomPlantSkinData>(type, nameof(IModPlantSkin.CustomPlantSkin));
                    RegisterPlantSkin(data);
                });

                RegHelper.RegisterByAttr<ModPlantSkin, CustomPlantSkinData>((attr, value) =>
                {
                    RegisterPlantSkin(value);
                });
            }));

            IGameAppEvent.AddCallback(new(RegHelper.LateRegisterTime, () =>
            {
                string skinPath = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "BepInEx", "plugins", "Skin");
                if (!Directory.Exists(skinPath)) Directory.CreateDirectory(skinPath);
                var options = new JsonSerializerOptions()
                {
                    WriteIndented = true
                };
                foreach (var path in Directory.GetFiles(skinPath, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        var bundle = AssetBundle.LoadFromFile(path);
                        if (bundle == null) continue;

                        if (!bundle.TryGetAsset<TextAsset>("config.json", out var textAsset) || textAsset == null)
                        {
                            Logger.LogWarning($"Can't find the config.json file in the AssetBundle ({path})");
                            continue;
                        }
                        string config = textAsset.text;
                        var stru = JsonSerializer.Deserialize<CustomPlantSkinFromFile>(config, options);
                        RegisterPlantSkin(new()
                        {
                            Id = stru.Id,
                            Prefab = bundle.GetAsset<GameObject>(stru.PrefabName),
                            Preview = bundle.GetAsset<GameObject>(stru.PreviewName),
                            BulletSkins = stru.BulletSkins.ToDictionary
                                (kvp => (BulletType)kvp.Key, kvp => kvp.Value.Select(name => bundle.GetAsset<GameObject>(name)).ToList())
                        });

                        bundle.Unload(false);
                    }
                    catch (Exception e)
                    {
                        Logger.LogError(
                            $"An exception occurred while loading the skin AssetBundle ({path}):\n" +
                            $"{Utils.Exception.FormatException(e)}");
                    }
                }
            }));
        }

        private static void RegisterPlantSkin(CustomPlantSkinData skin)
        {
            // 处理 ReousrcesManager 的列表
            var resMgr = GameAPP.resourcesManager;
            // 如果 mgr 里没有指定的植物类型, 新建
            if (!resMgr._plantPrefabs.TryGetValue(skin.Id, out var prefabs))
                resMgr._plantPrefabs[skin.Id] = prefabs = new();
            if (!resMgr._plantPreviews.TryGetValue(skin.Id, out var previews))
                resMgr._plantPreviews[skin.Id] = previews = new();

            var originalPrefab = resMgr.plantPrefabs[skin.Id];
            var originalPreview = resMgr.plantPreviews[skin.Id];

            var skinPrefab = skin.Prefab;
            var skinPreview = skin.Preview;

            if (prefabs.Count == 0) prefabs.Add(originalPrefab);
            if (previews.Count == 0) previews.Add(originalPreview);

            foreach (var comp in originalPrefab.GetComponents<Component>()) 
                if (skinPrefab.GetComponent(comp.GetIl2CppType()) == null)
                    skinPrefab.AddComponent(comp.GetIl2CppType());
            foreach (var comp in originalPreview.GetComponents<Component>())
                if (skinPreview.GetComponent(comp.GetIl2CppType()) == null)
                    skinPreview.AddComponent(comp.GetIl2CppType());


            var idx = prefabs.Count;
            skinPrefab.tag = "Plant";
            skinPreview.tag = "Preview";
            prefabs.Add(skinPrefab);
            previews.Add(skinPreview);

            // 写回 mgr
            resMgr._plantPrefabs[skin.Id] = prefabs;
            resMgr._plantPreviews[skin.Id] = previews;

            // 添加 CustomPlantSkins
            if (!resMgr.plantSkinDic.ContainsKey(skin.Id)) resMgr.plantSkinDic.Add(skin.Id, 0);
            if (!Variables.CustomPlantSkins.Value.TryGetValue(skin.Id, out var list))
                Variables.CustomPlantSkins.Value[skin.Id] = list = [];
            list.Add((idx, skin));
            Variables.CustomPlantSkins.Value[skin.Id] = list;
            UpdateIdx(skin.Id, resMgr.plantSkinDic[skin.Id]);
        }

        internal static int ToDicIdx(PlantType pt, int gameIdx) =>
            Variables.CustomPlantSkins.Value.TryGetValue(pt, out var list) ? list.FindIndex((tuple) => tuple.idx == gameIdx) : -1;

        internal static void UpdateIdx(PlantType pt, int gameIdx)
        {
            // 如果 ToDicIdx 的返回值 != -1 && 对应在 CustomPlantSkins 里的皮肤 struct 的子弹皮肤列表元素数量 > 0
            if (ToDicIdx(pt, gameIdx) is var result and not -1 && Variables.CustomPlantSkins.Value[pt][result].skin is { BulletSkins.Count: > 0 } skin)
                Variables.Runtime.CurrentSkins.Value[pt] = skin;
            else Variables.Runtime.CurrentSkins.Value.Remove(pt);
        }

        internal static GameObject? GetBulletSkinPrefab(PlantType pt, BulletType bt)
        {
            if (!Variables.Runtime.CurrentSkins.Value.TryGetValue(pt, out var skin) || skin.BulletSkins.Count <= 0 || !skin.BulletSkins.TryGetValue(bt, out var list)) 
                return null;
            return list.GetRandomItem();
        }
    }

    internal struct CustomPlantSkinFromFile
    {
        public int Id { get; set; }
        public string PrefabName { get; set; }
        public string PreviewName { get; set; }
        public Dictionary<int, List<string>> BulletSkins { get; set; }
    }
}
