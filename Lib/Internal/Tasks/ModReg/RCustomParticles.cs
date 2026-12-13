using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomParticles : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModParticle), (type, i) =>
                {
                    var data = IModData.GetData<CustomParticle>(type, nameof(IModParticle.CustomParticle));
                    RegisterParticle(data);
                });

                RegHelper.RegisterByAttr<ModParticle, CustomParticle>((attr, value) =>
                {
                    RegisterParticle(value);
                });
            }));
        }

        private static void RegisterParticle(CustomParticle particle)
        {
            if (GameAPP.resourcesManager.allParticles.Contains(particle.Id)) return;

            GameAPP.resourcesManager.particlePrefabs[particle.Id] = particle.Prefab;
            GameAPP.resourcesManager.allParticles.Add(particle.Id);
        }
    }
}
