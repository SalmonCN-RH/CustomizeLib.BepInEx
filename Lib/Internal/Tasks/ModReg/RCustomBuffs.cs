using Il2CppInterop.Runtime.Injection;
using Il2CppSystem.Dynamic.Utils;
using NewPVZ.GameLevel;
using System.Collections;
using System.Text;
using System.Text.Json;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomBuffs : IRegister
    {
        private static Dictionary<BuffType, IProcessBuff> Processors { get; set; } = new()
        {
            [BuffType.AdvancedBuff] = new AdvancedBuff(),
            [BuffType.UltimateBuff] = new UltimateBuff(),
            [BuffType.Debuff] = new DeBuff(),
            [BuffType.UnlockPlant] = new UnlockBuff(),
            [BuffType.InvestmentBuff] = new Invest()
        };

        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModBuff), (type, i) =>
                {
                    var buff = IModData.GetData<CustomBuff>(type, nameof(IModBuff.CustomBuff));
                    RegisterBuff(buff);
                });

                RegHelper.RegisterByAttr<ModBuff, CustomBuff>((_, value) =>
                {
                    RegisterBuff(value);
                });
            }));
        }

        private static void RegisterBuff(CustomBuff buff)
        {
            Variables.CustomBuffs.Value[(buff.BuffType, buff.Id)] = buff;

            var processor = Processors[buff.BuffType];
            processor.Desc(buff.Id, buff.Desc);
            processor.InjectEnum(buff.Id);
        }


        internal static bool ObjToBuff(Il2CppSystem.Object obj, out CustomBuff buff)
        {
            buff = default;
            if (obj == null) return false;

            ID id = default;
            BuffType type = buff.BuffType;
            switch (obj.GetIl2CppType().FullName)
            {
                case nameof(AdvBuff): id = obj.Unbox<AdvBuff>(); type = BuffType.AdvancedBuff; break;
                case nameof(UltiBuff): id = obj.Unbox<UltiBuff>(); type = BuffType.UltimateBuff; break;
                case nameof(TravelUnlocks): id = obj.Unbox<TravelUnlocks>(); type = BuffType.UnlockPlant; break;
                case nameof(TravelDebuff): id = obj.Unbox<TravelDebuff>(); type = BuffType.Debuff; break;
                case nameof(InvestBuff): id = obj.Unbox<InvestBuff>(); type = BuffType.InvestmentBuff; break;
                default: return false;
            }
            return Variables.CustomBuffs.Value.TryGetValue((type, id), out buff);
        }

        internal static void ModifyPool<T>(Il2CppSystem.Collections.Generic.List<T> pool, BuffType type, Func<int, T> toEnum, Func<T, ID> toID)
        {
            if (pool == null)
                return;
            var exist = new HashSet<int>();
            for (int i = pool.Count - 1; i >= 0; i--)
            {
                if (!Variables.CustomBuffs.Value.TryGetValue((type, toID(pool[i])), out var buff))
                    continue;
                if (!buff.Unlock())
                    pool.RemoveAt(i);
                else
                    exist.Add(toID(pool[i]));
            }
            foreach (var kv in Variables.CustomBuffs.Value)
                if (kv.Key.Item1 == type && !exist.Contains(kv.Key.Item2) && kv.Value.Unlock())
                    pool.Add(toEnum(kv.Key.Item2));
        }

        internal static void FileProcess(int level, int id, bool save)
        {
            try
            {
                var path = Path.Combine(Path.GetDirectoryName(SaveInfo.Instance.GetPath(level, id))!, $"level{level}_{id}.extra.json");
                if (save)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    List<ExtraSave> list = [.. Variables.Runtime.CustomBuffLevels.Value.Select(kvp => new ExtraSave()
                    {
                        BuffType = (int)kvp.Key.type,
                        Id = kvp.Key.id,
                        Level = kvp.Value
                    })];
                    File.WriteAllText(path, JsonSerializer.Serialize(list));
                    Variables.Runtime.CustomBuffLevels.Value.Clear();
                    Logger.LogInfo($"write to {path} with content {JsonSerializer.Serialize(list)}");
                }
                else
                {
                    Variables.Runtime.CustomBuffLevels.Value.Clear();
                    if (!File.Exists(path)) return;
                    var list = JsonSerializer.Deserialize<List<ExtraSave>>(File.ReadAllText(path))!;
                    Variables.Runtime.CustomBuffLevels.Value = list.ToDictionary(strc => ((BuffType)strc.BuffType, (ID)strc.Id), strc => strc.Level);
                    Logger.LogInfo($"read from {path} with content {File.ReadAllText(path)}");
                }
            }
            catch (Exception e)
            {
                Utils.Exception.FormatAndLogException(e);
            }
        }

        internal static IEnumerator SyncListAndLevel()
        {
            yield return null;

            static bool Sync<T>(Il2CppSystem.Collections.Generic.List<T> buffs, ID id, Func<ID, T> convert, BuffType buffType, 
                Dictionary<(BuffType, ID), int> levels, int setIfHave = 1)
            {
                var target = convert(id);
                if (levels.TryGetValue((buffType, id), out var current))
                {
                    if (buffs.Contains(target))
                    {
                        if (current == 0)
                        {
                            Logger.LogInfo("have but level is 0");
                            levels[(buffType, id)] = setIfHave;
                            return true;
                        }
                    }
                    else
                    {
                        if (current != 0)
                        {
                            Logger.LogInfo("not have but level is not 0");
                            levels[(buffType, id)] = 0;
                            return true;
                        }
                    }
                }
                else
                {
                    if (buffs.Contains(target))
                    {
                        Logger.LogInfo("have but level is 0");
                        levels[(buffType, id)] = setIfHave;
                        return true;
                    }
                }
                return false;
            }

            while (true)
            {
                var mgr = TravelMgr.Instance;
                while (mgr == null) yield return null;
                var data = TravelMgr.Instance.data;
                if (data != null)
                {
                    var cacheDic = Variables.Runtime.CustomBuffLevels.Value;
                    var dirty = false;
                    foreach (var (key, value) in Variables.CustomBuffs.Value)
                    {
                        var ((type, id), strc) = (key, value);
                        switch (type)
                        {
                            case BuffType.AdvancedBuff: dirty |= Sync(data.advBuffs, id, (id) => id, BuffType.AdvancedBuff, cacheDic); break;
                            case BuffType.UltimateBuff:
                                dirty |= Sync(data.ultiBuffs, id, (id) => id, BuffType.UltimateBuff, cacheDic);
                                dirty |= Sync(data.ultiBuffs_lv2, id, (id) => id, BuffType.UltimateBuff, cacheDic, 2);
                                break;
                            case BuffType.Debuff: dirty |= Sync(data.travelDebuffs, id, (id) => id, BuffType.Debuff, cacheDic); break;
                            case BuffType.InvestmentBuff: dirty |= Sync(data.investmentBuffs, id, (id) => id, BuffType.InvestmentBuff, cacheDic); break;
                            case BuffType.UnlockPlant: dirty |= Sync(data.unlockedPlants, id, (id) => id, BuffType.UnlockPlant, cacheDic); break;
                        }
                    }
                    if (dirty) Variables.Runtime.CustomBuffLevels.Value = cacheDic;
                }

                yield return null;
            }
        }

        private struct ExtraSave
        {
            public int BuffType { get; set; }
            public int Id { get; set; }
            public int Level { get; set; }
        }

        #region 词条处理
        #region 处理接口
        private interface IProcessBuff
        {
            public void Desc(int id, string desc);
            public void InjectEnum(int id);
            public void Other(CustomBuff buff);
        }
        #endregion

        #region 普通词条
        private sealed class AdvancedBuff : IProcessBuff
        {
            public void Desc(int id, string desc) => TravelDictionary.advancedBuffsText[(AdvBuff)id] = desc;
            public void InjectEnum(int id) => EnumInjector.InjectEnumValues<AdvBuff>(Utils.EnumInjector.PrepareDic(new()
            {
                [$"CustomBuff_AdvBuff_{id}"] = id
            }));
            public void Other(CustomBuff buff) 
            {
                if (buff.Icon.TryGetPlantIcon(out var plant))
                    TravelDictionary.AdvBuffPlantPairs[(AdvBuff)buff.Id] = plant;
            }
        }
        #endregion

        #region 解锁词条
        private sealed class UnlockBuff : IProcessBuff
        {
            public void Desc(int id, string desc) => TravelDictionary.unlocksText[(TravelUnlocks)id] = desc;
            public void InjectEnum(int id) => EnumInjector.InjectEnumValues<TravelUnlocks>(Utils.EnumInjector.PrepareDic(new()
            {
                [$"CustomBuff_TravelUnlocks_{id}"] = id
            }));
            public void Other(CustomBuff buff) { }
        }
        #endregion

        #region 强究词条
        private sealed class UltimateBuff : IProcessBuff
        {
            public void Desc(int id, string desc) => TravelDictionary.ultimateBuffsText[(UltiBuff)id] = desc;
            public void InjectEnum(int id) => EnumInjector.InjectEnumValues<UltiBuff>(Utils.EnumInjector.PrepareDic(new()
            {
                [$"CustomBuff_UltiBuff_{id}"] = id
            }));
            public void Other(CustomBuff buff) { }
        }
        #endregion

        #region 僵尸词条
        private sealed class DeBuff : IProcessBuff
        {
            public void Desc(int id, string desc) { }
            public void InjectEnum(int id) => EnumInjector.InjectEnumValues<TravelDebuff>(Utils.EnumInjector.PrepareDic(new()
            {
                [$"CustomBuff_TravelDebuff_{id}"] = id
            }));
            public void Other(CustomBuff buff) { }
        }
        #endregion

        #region 投资词条
        private sealed class Invest : IProcessBuff
        {
            public void Desc(int id, string desc) { }
            public void InjectEnum(int id) => EnumInjector.InjectEnumValues<InvestBuff>(Utils.EnumInjector.PrepareDic(new()
            {
                [$"CustomBuff_InvestBuff_{id}"] = id
            }));
            public void Other(CustomBuff buff) { }
        }
        #endregion
        #endregion
    }
}
