using CustomizeLib.BepInEx;
using CustomizeLib.BepInEx.Internal;
using GameLevel.RogueShooting;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using NewPVZ.GameLevel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

#pragma warning disable CA1050
public static class DevTools
{
    public static LayerMask ZombieLayer => LayerMask.GetMask("Zombie");
    public static float ColumnX =>
        Mouse.Instance != null ?
            (Mouse.Instance.GetBoxXFromColumn(1) - Mouse.Instance.GetBoxXFromColumn(0)) :
            1.35f;
    public static float RowY =>
        Mouse.Instance != null ?
            (Mouse.Instance.GetBoxYFromRow(1) - Mouse.Instance.GetBoxYFromRow(0)) :
            1.67f;

    public static GameObject SetParticleNotPooled(ParticleType particleType, Vector3 position, int row, bool setLayer = true, float lifeTime = 10f)
    {
        var prefab = GameAPP.resourcesManager.particlePrefabs[particleType];

        var go = UnityObject.Instantiate(
            prefab,
            position,
            Quaternion.identity,
            Board.Instance.transform
        );

        static void SetLayer(GameObject obj, int row)
        {
            if (obj.TryGetComponent<SpriteRenderer>(out var sprite))
                sprite.sortingLayerName = $"particle{row}";
            if (obj.TryGetComponent<ParticleSystemRenderer>(out var particle))
                particle.sortingLayerName = $"particle{row}";

            if (obj.transform.childCount <= 0)
                return;

            for (int i = 0; i < obj.transform.childCount; i++)
                SetLayer(obj.transform.GetChild(i).gameObject, row);
        }

        if (setLayer)
            SetLayer(go, row);

        UnityObject.Destroy(go, lifeTime);

        return go;
    }

    public static TEnum GetEnumValByName<TEnum>(string name) where TEnum : Enum => (TEnum)GetEnumValByName(typeof(TEnum), name);
    public static object GetEnumValByName(Type type, string name)
    {
        if (!type.IsEnum) throw new Exception($"Type {type} is not an enum type");
        if (Variables.CacheEnumNameValues.Value.TryGetValue(type, out var pairs))
            if (pairs.TryGetValue(name, out var value)) return value;
            else throw new Exception($"There's no enum value named {name} in {type}");

        var unbox = AccessTools.Method(typeof(Il2CppObjectBase), nameof(Il2CppObjectBase.Unbox)).MakeGenericMethod(type);
        var cache = new Dictionary<string, object>();
        foreach (var obj in Il2CppSystem.Enum.GetValues(type.Il2CppType()))
            cache[obj.ToString()] = unbox.Invoke(obj, [])!;
        Variables.CacheEnumNameValues.Value[type] = cache;
        if (cache.TryGetValue(name, out var c_value)) return c_value;
        else throw new Exception($"There's no enum value named {name} in {type}");
    }

    public static int GetCustomBuffLevel(BuffType buffType, ID id)
    {
        if (!Variables.Runtime.CustomBuffLevels.Value.TryGetValue((buffType, id), out var lv))
            lv = 0;
        return Variables.CustomBuffs.Value.TryGetValue((buffType, id), out var data)
            ? Mathf.Clamp(lv, 0, Mathf.Max(1, data.MaxLevel)) : lv;
    }

    /// <summary>
    /// 升级词条
    /// </summary>
    /// <param name="buffType">词条类型</param>
    /// <param name="id">词条 ID</param>
    /// <param name="force">IZ 升级 (无需升级词条)</param>
    /// <returns>升级是否成功</returns>
    public static bool UpgradeCustomBuff(BuffType buffType, ID id, bool force)
    {
        if (!Variables.CustomBuffs.Value.TryGetValue((buffType, id), out var data)) return false;
        if (!Variables.Runtime.CustomBuffLevels.Value.TryGetValue((buffType, id), out var lv)) lv = 0;
        int max = Mathf.Max(1, data.MaxLevel);
        var travelData = TravelMgr.Instance.data;

        int newLv = lv + 1;
        if (!force && lv < max) // 消耗升级
        {
            if (!Lawnf.TravelAdvanced(GetEnumValByName<AdvBuff>("升级"))) return false; // 没有升级词条直接跳过
            travelData.advBuffs.Remove(GetEnumValByName<AdvBuff>("升级"));
        }
        if (force && lv >= max)
            newLv = 0;

        Variables.Runtime.CustomBuffLevels.Value[(buffType, id)] = newLv;

        if (newLv > 0)
        {
            switch (buffType)
            {
                case BuffType.UnlockPlant: if (!travelData.unlockedPlants.Contains(id)) travelData.unlockedPlants.Add(id); break;
                case BuffType.AdvancedBuff: if (!travelData.advBuffs.Contains(id)) travelData.advBuffs.Add(id); break;
                case BuffType.UltimateBuff: if (!travelData.ultiBuffs.Contains(id)) travelData.ultiBuffs.Add(id); if (lv + 1 >= 2 && !travelData.ultiBuffs_lv2.Contains(id)) travelData.ultiBuffs_lv2.Add(id); break;
                case BuffType.Debuff: if (!travelData.travelDebuffs.Contains(id)) travelData.travelDebuffs.Add(id); break;
                case BuffType.InvestmentBuff: if (!travelData.investmentBuffs.Contains(id)) travelData.investmentBuffs.Add(id); break;
            }
        }
        else
        {
            switch (buffType)
            {
                case BuffType.UnlockPlant: travelData.unlockedPlants.Remove(id); break;
                case BuffType.AdvancedBuff: travelData.advBuffs.Remove(id); break;
                case BuffType.UltimateBuff: travelData.ultiBuffs.Remove(id); travelData.ultiBuffs_lv2.Remove(id); break;
                case BuffType.Debuff: travelData.travelDebuffs.Remove(id); break;
                case BuffType.InvestmentBuff: travelData.investmentBuffs.Remove(id); break;
            }
        }
        return true;
    }
}