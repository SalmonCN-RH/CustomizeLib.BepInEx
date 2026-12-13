using AlmanacData;
using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomZombies : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModZombie<>), (type, i) =>
                {
                    var data = IModData.GetData<CustomZombieData>(type, nameof(IModZombie<>.CustomZombie));
                    var almanac = IModData.GetData<CustomZombieAlmanac?>(type, nameof(IModZombie<>.CustomZombieAlmanac));
                    RegisterPlant(data, almanac, i!.GetGenericArguments()[0], type);
                });

                RegHelper.RegisterByAttr<ModZombie, (CustomZombieData, CustomZombieAlmanac?)>(
                    (attr, tuple) => RegisterPlant(tuple.Item1, tuple.Item2, attr.BaseType, attr.CustomType));

                PlantDataManager.ApplyModify();
            }));
        }

        private static void RegisterPlant(CustomZombieData data, CustomZombieAlmanac? almanac, Type baseType, Type? customType = null)
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp(baseType)) ClassInjector.RegisterTypeInIl2Cpp(baseType);
            if (customType != null && !ClassInjector.IsTypeRegisteredInIl2Cpp(customType)) ClassInjector.RegisterTypeInIl2Cpp(customType);

            // 本体
            data.Prefab.AddComponent(baseType.Il2CppType());
            if (customType != null) data.Prefab.AddComponent(customType.Il2CppType());

            if (GameAPP.resourcesManager.allZombieTypes.Contains(data.Id)) return; // 如果已有则跳过

            GameAPP.resourcesManager.zombiePrefabs[data.Id] = data.Prefab;
            GameAPP.resourcesManager.zombiePrefabs[data.Id].tag = "Zombie"; // 打tag
            GameAPP.resourcesManager.zombieSprites[data.Id] = data.Preview;
            GameAPP.resourcesManager.allZombieTypes.Add(data.Id);
            ZombieDataManager.zombieDataDic.Add(data.Id, data.ToZombieData());

            // 图鉴
            if (almanac != null)
            {
                Utils.NativeClass.Initialize(typeof(AlmanacDataLoader));
                AlmanacDataLoader.zombieDatas[data.Id] = almanac.Value.ToPlantInfo();
            }
        }
    }
}
