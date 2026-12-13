using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    #region 基类
    /// <summary>
    /// 注册二创的接口
    /// </summary>
    public partial interface IModData { }

    public partial interface IGenericModData : IModData { }

    /// <summary>
    /// 用于特性注册, <typeparamref name="TDesc"/> 为该特性描述的成员应为什么类型
    /// </summary>
    /// <typeparam name="TDesc">描述成员应为什么类型</typeparam>
    public partial interface IRegisterAttribute<TDesc> { }
    #endregion

    #region 二创植物
    /// <summary>
    /// 二创植物
    /// </summary>
    /// <typeparam name="TBase">植物基类</typeparam>
    public partial interface IModPlant<TBase> : IGenericModData where TBase : Plant
    {
        public CustomPlantData CustomPlant { get; }
        public CustomPlantAlmanac? CustomPlantAlmanac { get; }
    }

    /// <summary>
    /// 二创植物
    /// </summary>
    /// <param name="baseType">基类</param>
    /// <param name="customType">自定义类</param>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModPlant(Type baseType, Type? customType = null) : Attribute, IRegisterAttribute<(CustomPlantData, CustomPlantAlmanac?)>
    {
        internal Type BaseType { get; private set; } = baseType;
        internal Type? CustomType { get; private set; } = customType;
    }
    #endregion

    #region 二创子弹
    /// <summary>
    /// 二创子弹
    /// </summary>
    /// <typeparam name="TBase">子弹基类</typeparam>
    public partial interface IModBullet<TBase> : IGenericModData where TBase : Bullet
    {
        public CustomBullet CustomBullet { get; }
    }

    /// <summary>
    /// 二创子弹
    /// </summary>
    /// <param name="baseType">基类</param>
    /// <param name="customType">自定义类</param>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModBullet(Type baseType, Type? customType = null) : Attribute, IRegisterAttribute<CustomBullet>
    {
        internal Type BaseType { get; private set; } = baseType;
        internal Type? CustomType { get; private set; } = customType;
    }
    #endregion

    #region 二创词条
    /// <summary>
    /// 二创词条
    /// </summary>
    public partial interface IModBuff : IModData
    {
        public CustomBuff CustomBuff { get; }
    }


    /// <summary>
    /// 二创词条
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModBuff() : Attribute, IRegisterAttribute<CustomBuff> { }
    #endregion

    #region 二创配方
    /// <summary>
    /// 二创配方
    /// </summary>
    public partial interface IModFusionRecipe
    {
        public CustomFusionRecipe CustomFusionRecipe { get; }
    }

    /// <summary>
    /// 二创配方
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModFusionRecipe() : Attribute, IRegisterAttribute<CustomFusionRecipe> { }
    #endregion

    #region 二创音效
    /// <summary>
    /// 二创音效
    /// </summary>
    public partial interface IModSound
    {
        public CustomSound CustomSound { get; }
    }

    /// <summary>
    /// 二创音效
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModSound() : Attribute, IRegisterAttribute<CustomSound> { }
    #endregion

    #region 二创粒子
    /// <summary>
    /// 二创粒子
    /// </summary>
    public partial interface IModParticle
    {
        public CustomParticle CustomParticle { get; }
    }

    /// <summary>
    /// 二创粒子
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModParticle() : Attribute { }
    #endregion

    #region 二创音乐
    /// <summary>
    /// 二创音乐
    /// </summary>
    public partial interface IModMusic
    {
        public CustomMusic CustomMusic { get; }
    }

    /// <summary>
    /// 二创音乐
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModMusic() : Attribute, IRegisterAttribute<CustomMusic> { }
    #endregion

    #region 二创僵尸
    /// <summary>
    /// 二创僵尸
    /// </summary>
    /// <typeparam name="TBase">僵尸基类</typeparam>
    public partial interface IModZombie<TBase> : IGenericModData where TBase : Zombie
    {
        public CustomZombieData CustomZombie { get; }
        public CustomZombieAlmanac? CustomZombieAlmanac { get; }
    }

    /// <summary>
    /// 二创僵尸
    /// </summary>
    /// <param name="baseType">基类</param>
    /// <param name="customType">自定义类</param>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModZombie(Type baseType, Type? customType = null) : Attribute, IRegisterAttribute<(CustomZombieData, CustomZombieAlmanac?)>
    {
        internal Type BaseType { get; private set; } = baseType;
        internal Type? CustomType { get; private set; } = customType;
    }
    #endregion

    #region 二创皮肤
    /// <summary>
    /// 二创皮肤
    /// </summary>
    public partial interface IModPlantSkin
    {
        public CustomPlantSkinData CustomPlantSkin { get; }
    }

    /// <summary>
    /// 二创皮肤
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class ModPlantSkin() : Attribute, IRegisterAttribute<CustomPlantSkinData> { }
    #endregion
}
