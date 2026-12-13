using AlmanacData;
using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomPlants : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModPlant<>), (type, i) =>
                {
                    var data = IModData.GetData<CustomPlantData>(type, nameof(IModPlant<>.CustomPlant));
                    var almanac = IModData.GetData<CustomPlantAlmanac?>(type, nameof(IModPlant<>.CustomPlantAlmanac));
                    RegisterPlant(data, almanac, i!.GetGenericArguments()[0], type);
                });

                RegHelper.RegisterByAttr<ModPlant, (CustomPlantData, CustomPlantAlmanac?)>(
                    (attr, tuple) => RegisterPlant(tuple.Item1, tuple.Item2, attr.BaseType, attr.CustomType));

                PlantDataManager.ApplyModify();
            }));
        }

        private static void RegisterPlant(CustomPlantData data, CustomPlantAlmanac? almanac, Type baseType, Type? customType = null)
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp(baseType)) ClassInjector.RegisterTypeInIl2Cpp(baseType);
            if (customType != null && !ClassInjector.IsTypeRegisteredInIl2Cpp(customType)) ClassInjector.RegisterTypeInIl2Cpp(customType);

            // 本体
            data.Prefab.AddComponent(baseType.Il2CppType());
            if (customType != null) data.Prefab.AddComponent(customType.Il2CppType());

            if (GameAPP.resourcesManager.allPlants.Contains(data.Id)) return; // 如果已有则跳过

            GameAPP.resourcesManager.plantPrefabs[data.Id] = data.Prefab;
            GameAPP.resourcesManager.plantPrefabs[data.Id].tag = "Plant"; // 打tag
            GameAPP.resourcesManager.plantPreviews[data.Id] = data.Preview;
            GameAPP.resourcesManager.plantPreviews[data.Id].tag = "Preview"; // 打tag
            GameAPP.resourcesManager.allPlants.Add(data.Id);
            PlantDataManager.PlantData_Default.Add(data.Id, data.ToPlantData()); // 添加plantdata
            PlantDataManager.PlantData_Modified.Add(data.Id, data.ToPlantData()); // 添加plantdata

            foreach (var (a, b) in data.Fusions)
                MixData.AddOrderedRecipe(a, b, data.Id);

            // 图鉴
            if (almanac != null)
            {
                Utils.NativeClass.Initialize(typeof(AlmanacDataLoader));
                AlmanacDataLoader.plantDatas[data.Id] = almanac.Value.ToPlantInfo();
                PlantDataManager.unlocked[data.Id] = PlantDataManager.CheckIfPlantUnlock(data.Id);
            }
        }
    }
}
