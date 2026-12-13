using AlmanacData;
using Il2CppInterop.Runtime.Injection;
using NewPVZ;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx
{
    #region API 用的结构体

    /// <summary>
    /// 自定义植物数据
    /// </summary>
    /// <param name="id">植物 ID</param>
    /// <param name="prefab">植物 Prefab</param>
    /// <param name="preview">植物 Preview</param>
    /// <param name="fusions">融合配方</param>
    /// <param name="attackInterval">攻击间隔</param>
    /// <param name="produceInterval">生产间隔</param>
    /// <param name="attackDamage">攻击伤害</param>
    /// <param name="maxHealth">最大血量</param>
    /// <param name="cd">冷却</param>
    /// <param name="sun">阳光</param>
    public struct CustomPlantData(
        [NotNull] ID id, [NotNull] GameObject prefab, [NotNull] GameObject preview, [NotNull] List<(ID a, ID b)> fusions, [NotNull] float attackInterval, 
        [NotNull] float produceInterval, [NotNull] int attackDamage, [NotNull] int maxHealth, [NotNull] float cd, [NotNull] int sun)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public GameObject Prefab { get; set; } = prefab;
        [NotNull] public GameObject Preview { get; set; } = preview;
        [NotNull] public List<(ID a, ID b)> Fusions { get; set; } = fusions;
        [NotNull] public float AttackInterval { get; set; } = attackInterval;
        [NotNull] public float ProduceInterval { get; set; } = produceInterval;
        [NotNull] public int AttackDamage { get; set; } = attackDamage;
        [NotNull] public int MaxHealth { get; set; } = maxHealth;
        [NotNull] public float CD { get; set; } = cd;
        [NotNull] public int Sun { get; set; } = sun;

        internal readonly PlantDataManager.PlantData ToPlantData()
        {
            return new()
            {
                attackDamage = AttackDamage,
                attackInterval = AttackInterval,
                cd = CD,
                cost = Sun,
                maxHealth = MaxHealth,
                produceInterval = ProduceInterval,
                thePlantType = Id
            };
        }
    }

    /// <summary>
    /// 自定义植物图鉴数据
    /// </summary>
    /// <param name="id">植物 ID</param>
    /// <param name="cost">植物价格</param>
    /// <param name="info">植物信息</param>
    /// <param name="introduce">植物介绍</param>
    /// <param name="name">植物名</param>
    public struct CustomPlantAlmanac([NotNull] ID id, [NotNull] string cost, [NotNull] string info, [NotNull] string introduce, [NotNull] string name)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public string Cost { get; set; } = cost;
        [NotNull] public string Info { get; set; } = info;
        [NotNull] public string Introduce { get; set; } = introduce;
        [NotNull] public string Name { get; set; } = name;

        internal readonly PlantInfo ToPlantInfo()
        {
            return new()
            {
                seedType = Id,
                cost = Cost,
                info = Info,
                introduce = Introduce,
                name = Name
            };
        }

        public static implicit operator CustomPlantAlmanac(PlantInfo plantInfo)
        {
            return new(
                id: plantInfo.seedType,
                cost: plantInfo.cost,
                info: plantInfo.info,
                introduce: plantInfo.introduce,
                name: plantInfo.name);
        }
    }

    /// <summary>
    /// 通用 int -> 各类 Enum 工具
    /// </summary>
    /// <param name="id">int值</param>
    public readonly struct ID(int id)
    {
        // data
        private readonly int id = id;

        // cons
        public ID(PlantType id) : this((int)id) { }
        public ID(ZombieType id) : this((int)id) { }
        public ID(BulletType id) : this((int)id) { }
        public ID(SoundType id) : this((int)id) { }
        public ID(MusicType id) : this((int)id) { }
        public ID(ParticleType id) : this((int)id) { }
        public ID(AdvBuff id) : this((int)id) { }
        public ID(UltiBuff id) : this((int)id) { }
        public ID(TravelDebuff id) : this((int)id) { }
        public ID(TravelUnlocks id) : this((int)id) { }
        public ID(InvestBuff id) : this((int)id) { }

        public override string ToString() => id.ToString();

        // ID -> other
        public static implicit operator int(ID id) => id.id;
        public static implicit operator PlantType(ID id) => id.id.ToEnum<PlantType>();
        public static implicit operator ZombieType(ID id) => id.id.ToEnum<ZombieType>();
        public static implicit operator BulletType(ID id) => id.id.ToEnum<BulletType>();
        public static implicit operator SoundType(ID id) => id.id.ToEnum<SoundType>();
        public static implicit operator MusicType(ID id) => id.id.ToEnum<MusicType>();
        public static implicit operator ParticleType(ID id) => id.id.ToEnum<ParticleType>();
        public static implicit operator AdvBuff(ID id) => id.id.ToEnum<AdvBuff>();
        public static implicit operator UltiBuff(ID id) => id.id.ToEnum<UltiBuff>();
        public static implicit operator TravelDebuff(ID id) => id.id.ToEnum<TravelDebuff>();
        public static implicit operator TravelUnlocks(ID id) => id.id.ToEnum<TravelUnlocks>();
        public static implicit operator InvestBuff(ID id) => id.id.ToEnum<InvestBuff>();

        // other -> ID
        public static implicit operator ID(int id) => new(id);
        public static implicit operator ID(PlantType id) => new(id);
        public static implicit operator ID(ZombieType id) => new(id);
        public static implicit operator ID(BulletType id) => new(id);
        public static implicit operator ID(SoundType id) => new(id);
        public static implicit operator ID(MusicType id) => new(id);
        public static implicit operator ID(ParticleType id) => new(id);
        public static implicit operator ID(AdvBuff id) => new(id);
        public static implicit operator ID(UltiBuff id) => new(id);
        public static implicit operator ID(TravelDebuff id) => new(id);
        public static implicit operator ID(InvestBuff id) => new(id);
        public static implicit operator ID(TravelUnlocks id) => new(id);
    }

    /// <summary>
    /// 自定义子弹
    /// </summary>
    /// <param name="id">子弹 ID</param>
    /// <param name="prefab">子弹 Prefab</param>
    public struct CustomBullet([NotNull] ID id, [NotNull] GameObject prefab)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public GameObject Prefab { get; set; } = prefab;
    }

    public struct CustomSound([NotNull] ID id, [NotNull] AudioClip clip)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public AudioClip Clip { get; set; } = clip;
    }

    public struct CustomMusic([NotNull] ID id, [NotNull] AudioClip music, [NotNull] string name = "DefaultCustomMusicName")
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public AudioClip Music { get; set; } = music;
        [NotNull] public string Name { get; set; } = name;
    }

    public struct CustomParticle([NotNull] ID id, [NotNull] GameObject prefab)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public GameObject Prefab { get; set; } = prefab;
    }

    /// <summary>
    /// 自定义词条
    /// </summary>
    /// <param name="id">词条 ID</param>
    /// <param name="desc">词条描述</param>
    /// <param name="buffType">词条类型</param>
    /// <param name="icon">词条图标</param>
    /// <param name="unlock">出现条件</param>
    /// <param name="cost">价格</param>
    /// <param name="bg">背景</param>
    /// <param name="type">类型 (用于词条图鉴)</param>
    /// <param name="maxLevel">最大等级</param>
    public struct CustomBuff([NotNull] ID id, [NotNull] string desc, [NotNull] BuffType buffType, CustomBuff.IconType? icon = null, 
        Func<bool>? unlock = null, Func<int>? cost = null, CustomBuff.Background? bg = null!, [NotNull] string type = "", [NotNull] int maxLevel = 1)
    {
        public struct IconType([NotNull] object icon)
        {
            public readonly bool TryGetPlantIcon(out PlantType i)
            {
                if (icon is PlantType plantIcon)
                {
                    i = plantIcon;
                    return true;
                }
                else
                {
                    i = PlantType.Nothing;
                    return false;
                }
            }
            public readonly bool TryGetZombieIcon(out ZombieType i)
            {
                if (icon is ZombieType zombieIcon)
                {
                    i = zombieIcon;
                    return true;
                }
                else
                {
                    i = ZombieType.Nothing;
                    return false;
                }
            }

            public static implicit operator IconType(PlantType icon) => new(icon);
            public static implicit operator IconType(ZombieType icon) => new(icon);
        }
        public struct Background([NotNull] int bg)
        {
            // 成员
            public const int DayID = 0;
            public const int NightID = 1;
            public const int PoolID = 2;

            public static Background Day => new(DayID);
            public static Background Night => new(NightID);
            public static Background Pool => new(PoolID);

            public readonly TravelBuffOptionButton.BgType GetOptionBgType() => bg.ToEnum<TravelBuffOptionButton.BgType>();
            public readonly TravelStoreWindow.BgType GetStoreBgType() => bg.ToEnum<TravelStoreWindow.BgType>();

            public static implicit operator Background(TravelBuffOptionButton.BgType bg) => new((int)bg);
            public static implicit operator Background(TravelStoreWindow.BgType bg) => new((int)bg);
        }

        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public string Desc { get; set; } = desc;
        [NotNull] public BuffType BuffType { get; set; } = buffType;
        [NotNull] public IconType Icon { get; set; } = icon ?? (new(PlantType.Nothing));
        [NotNull] public int MaxLevel { get; set; } = maxLevel;
        [NotNull] public Func<bool> Unlock { get; set; } = unlock ?? (() => true);
        [NotNull] public Func<int> Cost { get; set; } = cost ?? (() => 5000);
        [NotNull] public Background BuffBg { get; set; } = bg ?? (Background.Day);
        [NotNull] public string Type { get; set; } = type;
    }

    /// <summary>
    /// 自定义融合配方
    /// </summary>
    /// <param name="baseType">底植物</param>
    /// <param name="mixType">融合植物</param>
    /// <param name="result">结果植物</param>
    /// <param name="order">有序</param>
    public struct CustomFusionRecipe([NotNull] ID baseType, [NotNull] ID mixType, [NotNull] ID result, [NotNull] bool order = true)
    {
        [NotNull] public ID BaseType { get; set; } = baseType;
        [NotNull] public ID MixType { get; set; } = mixType;
        [NotNull] public ID Result { get; set; } = result;
        [NotNull] public bool Ordered { get; set; } = order;

        public static implicit operator (ID, ID)(CustomFusionRecipe recipe) => (recipe.BaseType, recipe.MixType);
    }

    /// <summary>
    /// 自定义僵尸数据
    /// </summary>
    /// <param name="id">僵尸 ID</param>
    /// <param name="prefab">僵尸 Prefab</param>
    /// <param name="preview">僵尸 Preview</param>
    /// <param name="attackDamage">攻击伤害</param>
    /// <param name="maxHealth">最大血量</param>
    /// <param name="firstArmorMaxHealth">一类防具最大血量</param>
    /// <param name="secondArmorMaxHealth">二类防具最大血量</param>
    /// <param name="armor">护甲</param>
    /// <param name="cd">冷却</param>
    /// <param name="sun">阳光</param>
    /// <param name="summonLevel">生成等级</param>
    /// <param name="summonWeight">生成权重</param>
    public struct CustomZombieData([NotNull] ID id, [NotNull] GameObject prefab, [NotNull] Sprite preview, [NotNull] int attackDamage, [NotNull] int maxHealth, 
        [NotNull] int firstArmorMaxHealth, [NotNull] int secondArmorMaxHealth, [NotNull] float armor, [NotNull] float cd, [NotNull] int sun, 
        [NotNull] int summonLevel, [NotNull] int summonWeight)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public GameObject Prefab { get; set; } = prefab;
        [NotNull] public Sprite Preview { get; set; } = preview;
        [NotNull] public int AttackDamage { get; set; } = attackDamage;
        [NotNull] public int MaxHealth { get; set; } = maxHealth;
        [NotNull] public int FirstArmorMaxHealth { get; set; } = firstArmorMaxHealth;
        [NotNull] public int SecondArmorMaxHealth { get; set; } = secondArmorMaxHealth;
        [NotNull] public float Armor { get; set; } = armor;
        [NotNull] public float CD { get; set; } = cd;
        [NotNull] public int Sun { get; set; } = sun;
        [NotNull] public int SummonLevel { get; set; } = summonLevel;
        [NotNull] public int SummonWeight { get; set; } = summonWeight;

        internal readonly ZombieDataManager.ZombieData ToZombieData()
        {
            return new()
            {
                theZombieType = Id,
                cd = CD,
                cost = Sun,
                summonLevel = SummonLevel,
                summonWeight = SummonWeight,
                theMaxHealth = MaxHealth,
                theFirstArmorMaxHealth = FirstArmorMaxHealth,
                theSecondArmorMaxHealth = SecondArmorMaxHealth,
                armor = Armor,
                theAttackDamage = AttackDamage
            };
        }
    }

    /// <summary>,
    /// 自定义僵尸图鉴数据
    /// </summary>
    /// <param name="id">僵尸 ID</param>
    /// <param name="info">僵尸信息</param>
    /// <param name="introduce">僵尸介绍</param>
    /// <param name="name">僵尸名</param>
    public struct CustomZombieAlmanac([NotNull] ID id, [NotNull] string info, [NotNull] string introduce, [NotNull] string name)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public string Info { get; set; } = info;
        [NotNull] public string Introduce { get; set; } = introduce;
        [NotNull] public string Name { get; set; } = name;

        internal readonly ZombieInfo ToPlantInfo()
        {
            return new()
            {
                theZombieType = Id,
                info = Info,
                introduce = Introduce,
                name = Name
            };
        }

        public static implicit operator CustomZombieAlmanac(ZombieInfo zombieInfo)
        {
            return new(
                id: zombieInfo.theZombieType,
                info: zombieInfo.info,
                introduce: zombieInfo.introduce,
                name: zombieInfo.name);
        }
    }

    /// <summary>
    /// 自定义植物皮肤
    /// </summary>
    /// <param name="id">植物 ID</param>
    /// <param name="prefab">植物 Prefab</param>
    /// <param name="preview">植物 Preview</param>
    /// <param name="bulletSkins">子弹皮肤</param>
    public struct CustomPlantSkinData([NotNull] ID id, [NotNull] GameObject prefab, [NotNull] GameObject preview,
        Dictionary<BulletType, List<GameObject>>? bulletSkins = null)
    {
        [NotNull] public ID Id { get; set; } = id;
        [NotNull] public GameObject Prefab { get; set; } = prefab;
        [NotNull] public GameObject Preview { get; set; } = preview;
        [NotNull] public Dictionary<BulletType, List<GameObject>> BulletSkins { get; set; } = bulletSkins ?? [];
    }
    #endregion

    #region API 的工具
    public static class CuLibPriority
    {
        public const int Early = 0;
        public const int Default = 500;
        public const int Late = 1000;
    }
    #endregion
}
