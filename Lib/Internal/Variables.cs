using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal
{
    internal sealed class LibFormatter : IDataKeyFormatter
    {
        private static Lazy<LibFormatter> LazyInstance { get; set; } = new(() => new());
        internal static LibFormatter Instance => LazyInstance.Value;

        public string FormatKey(string key) => $"CustomizeLib::{key}";
    }

    internal static class Variables
    {
        // utils
        public static StoreDataBox<Dictionary<string, AssetBundle>> LoadedAssetBundles =
            DataStore.Get<Dictionary<string, AssetBundle>>("Utils.LoadedAssetBundles", LibFormatter.Instance).WithDefaultValue([]);
        public static StoreDataBox<Dictionary<PlantType, HashSet<string>>> PlantDatas =
            DataStore.Get<Dictionary<PlantType, HashSet<string>>>("Utils.PlantDatas", LibFormatter.Instance).WithDefaultValue([]);
        public static StoreDataBox<Dictionary<ZombieType, HashSet<string>>> ZombieDatas =
            DataStore.Get<Dictionary<ZombieType, HashSet<string>>>("Utils.ZombieDatas", LibFormatter.Instance).WithDefaultValue([]);

        // register
        public static StoreDataBox<Dictionary<(BuffType, ID), CustomBuff>> CustomBuffs =
            DataStore.Get<Dictionary<(BuffType Type, ID Id), CustomBuff>>("Register.CustomBuffs", LibFormatter.Instance).WithDefaultValue([]);
        public static StoreDataBox<Dictionary<PlantType, List<(int idx, CustomPlantSkinData skin)>>> CustomPlantSkins =
            DataStore.Get<Dictionary<PlantType, List<(int, CustomPlantSkinData)>>>("Register.CustomPlantSkins", LibFormatter.Instance).WithDefaultValue([]);
        public static StoreDataBox<HashSet<BulletType>> BulletSkinSet =
            DataStore.Get<HashSet<BulletType>>("Register.CustomSkinSet", LibFormatter.Instance).WithDefaultValue([]);

        // cache
        public static StoreDataBox<Dictionary<Type, Dictionary<string, object>>> CacheEnumNameValues =
            DataStore.Get<Dictionary<Type, Dictionary<string, object>>>("Cache.CacheEnumNameValues", LibFormatter.Instance).WithDefaultValue([]);

        internal static class Runtime
        {
            public static StoreDataBox<Dictionary<(BuffType type, ID id), int>> CustomBuffLevels =
                DataStore.Get<Dictionary<(BuffType type, ID id), int>>("Runtime.CustomBuffLevels", LibFormatter.Instance).WithDefaultValue([]);
            public static StoreDataBox<Dictionary<PlantType, CustomPlantSkinData>> CurrentSkins =
                DataStore.Get<Dictionary<PlantType, CustomPlantSkinData>>("Runtime.CurrentSkins", LibFormatter.Instance).WithDefaultValue([]);
        }
    }
}
