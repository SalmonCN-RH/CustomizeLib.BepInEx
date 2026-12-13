using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomMusics : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.LateRegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModMusic), (type, i) =>
                {
                    var data = IModData.GetData<CustomMusic>(type, nameof(IModMusic.CustomMusic));
                    RegisterMusic(data);
                });

                RegHelper.RegisterByAttr<ModMusic, CustomMusic>((attr, value) =>
                {
                    RegisterMusic(value);
                });
            }));
        }

        private static void RegisterMusic(CustomMusic music)
        {
            GameAPP.soundManager.musics.Add(music.Id, music.Music);
            SoundManager.MusicNames.Add(music.Id, music.Name);
        }
    }
}
