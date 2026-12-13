using CustomizeLib.BepInEx.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class TypeMgrExtra
        {
            public static void AddPlant(PlantType plantType, string data) => 
                Variables.PlantDatas.Value[plantType] = [.. Variables.PlantDatas.Value.GetValueOrDefault(plantType, []), .. data.ToIEnumerable()];

            public static void AddZombie(ZombieType zombieType, string data) =>
                Variables.ZombieDatas.Value[zombieType] = [.. Variables.ZombieDatas.Value.GetValueOrDefault(zombieType, []), .. data.ToIEnumerable()];

            public static void RemovePlant(PlantType plantType, string data) =>
                Variables.PlantDatas.Value.GetValueOrDefault(plantType, []).Remove(data);

            public static void RemoveZombie(ZombieType zombieType, string data) =>
                Variables.ZombieDatas.Value.GetValueOrDefault(zombieType, []).Remove(data);
        }
    }
}
