using Il2CppInterop.Runtime.Injection;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomBullets : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModBullet<>), (type, i) =>
                {
                    var data = IModData.GetData<CustomBullet>(type, nameof(IModBullet<>.CustomBullet));
                    RegisterBullet(data, i!.GetGenericArguments()[0], type);
                });

                RegHelper.RegisterByAttr<ModBullet, CustomBullet>((attr, value) =>
                {
                    RegisterBullet(value, attr.BaseType, attr.CustomType);
                });
            }));
        }

        private static void RegisterBullet(CustomBullet bullet, Type baseType, Type? customType = null)
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp(baseType)) ClassInjector.RegisterTypeInIl2Cpp(baseType);
            if (customType != null && !ClassInjector.IsTypeRegisteredInIl2Cpp(customType)) ClassInjector.RegisterTypeInIl2Cpp(customType);

            bullet.Prefab.AddComponent(baseType.Il2CppType());
            if (customType != null) bullet.Prefab.AddComponent(customType.Il2CppType());

            if (GameAPP.resourcesManager.allBullets.Contains(bullet.Id)) return; // 如果已有则跳过

            GameAPP.resourcesManager.bulletPrefabs[bullet.Id] = bullet.Prefab;
            GameAPP.resourcesManager.allBullets.Add(bullet.Id);
        }
    }
}
