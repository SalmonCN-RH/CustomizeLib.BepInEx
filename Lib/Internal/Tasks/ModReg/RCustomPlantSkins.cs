using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using UnityEngine;
using CustomizeLib.BepInEx.Internal.Components.ScriptSkin;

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
        }

        internal static int RegisterPlantSkin(CustomPlantSkinData skin)
        {
            // 处理 ReousrcesManager 的列表
            var resMgr = GameAPP.resourcesManager;
            // 如果 mgr 里没有指定的植物类型, 新建
            if (!resMgr._plantPrefabs.TryGetValue(skin.Id, out var prefabs))
                resMgr._plantPrefabs[skin.Id] = prefabs = new();
            if (!resMgr._plantPreviews.TryGetValue(skin.Id, out var previews))
                resMgr._plantPreviews[skin.Id] = previews = new();

            resMgr.plantPrefabs.TryGetValue(skin.Id, out var originalPrefab);
            resMgr.plantPreviews.TryGetValue(skin.Id, out var originalPreview);

            var skinPrefab = skin.Prefab;
            var skinPreview = skin.Preview;

            if (prefabs.Count == 0 && originalPrefab != null) prefabs.Add(originalPrefab);
            if (previews.Count == 0 && originalPreview != null) previews.Add(originalPreview);

            if (originalPrefab != null)
            {
                foreach (var comp in originalPrefab.GetComponents<Component>())
                    if (skinPrefab.GetComponent(comp.GetIl2CppType()) == null)
                        skinPrefab.AddComponent(comp.GetIl2CppType());
            }

            if (originalPreview != null)
            {
                foreach (var comp in originalPreview.GetComponents<Component>())
                    if (skinPreview.GetComponent(comp.GetIl2CppType()) == null)
                        skinPreview.AddComponent(comp.GetIl2CppType());
            }

            var baseCount = Math.Max(prefabs.Count, previews.Count);
            while (prefabs.Count < baseCount) prefabs.Add(originalPrefab ?? skinPrefab);
            while (previews.Count < baseCount) previews.Add(originalPreview ?? skinPreview);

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

            skin.BulletSkins?.DoAll(kvp => Variables.BulletSkinSet.Value.Add(kvp.Key));
            return idx;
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

        internal static void OnSkinChanged(PlantType plantType, int oldIndex, int newIndex)
        {
            if (oldIndex == newIndex) return;

            var oldCustomIndex = ToDicIdx(plantType, oldIndex);
            var newCustomIndex = ToDicIdx(plantType, newIndex);

            SkinScript.ExecuteSkinSwitch(plantType, oldIndex, entering: false, oldIndex, newIndex);
            SkinScript.ExecuteSkinSwitch(plantType, newIndex, entering: true, oldIndex, newIndex);
        }

        internal static GameObject? GetBulletSkinPrefab(PlantType pt, BulletType bt)
        {
            if (!Variables.Runtime.CurrentSkins.Value.TryGetValue(pt, out var skin) || skin.BulletSkins.Count <= 0 || !skin.BulletSkins.TryGetValue(bt, out var list)) 
                return null;
            return list.GetRandomItem();
        }

        internal static Transform FindChild(Transform transform, string name)
        {
            for (int i = 0; i < transform.childCount; ++i)
            {
                var child = transform.GetChild(i);
                if (child.name == name) return child;
                var result = FindChild(child, name);
                if (result != null) return result;
            }
            return null!;
        }
    }
}
