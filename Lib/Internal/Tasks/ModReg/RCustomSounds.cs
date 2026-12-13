namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomSounds : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.LateRegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModSound), (type, i) =>
                {
                    var data = IModData.GetData<CustomSound>(type, nameof(IModSound.CustomSound));
                    RegisterSound(data);
                });

                RegHelper.RegisterByAttr<ModSound, CustomSound>((attr, value) =>
                {
                    RegisterSound(value);
                });
            }));
        }

        private static void RegisterSound(CustomSound sound)
        {
            if (GameAPP.soundManager.sounds.ContainsKey(sound.Id)) return;
            GameAPP.soundManager.sounds.Add(sound.Id, sound.Clip);
        }
    }
}
