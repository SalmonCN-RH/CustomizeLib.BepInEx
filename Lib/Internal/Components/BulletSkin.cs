using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

using RCustomPlantSkins = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomPlantSkins;

namespace CustomizeLib.BepInEx.Internal.Components
{
    [RegisterTypeInIl2Cpp]
    internal class BulletSkin : MonoBehaviour
    {
        internal const string ObjName = "BulletSkinChild";
        private const int RetryCount = 3;

        private Bullet Bullet => GetComponent<Bullet>();
        private PlantType? Source => (Bullet.fromType is var fromType && fromType != PlantType.Nothing) ? 
            fromType : (Bullet.from?.thePlantType);
        public uint Generation { get; set; } = 0;
        private int Retry { get; set; } = RetryCount;

        private void Awake()
        {
            Retry = RetryCount;
        }

        private void LateUpdate()
        {
            var bullet = Bullet;
            if (bullet == null || Generation != bullet.EventGeneration || !gameObject.activeSelf)
            {
                Destroy(this);
                return;
            }

            if (--Retry <= 0)
            {
                Destroy(this);
                return;
            }
            if (Source == null || !Source.HasValue) return;

            var prefab = RCustomPlantSkins.GetBulletSkinPrefab(Source.Value, bullet.theBulletType);
            if (prefab != null)
            {
                var renderers = new List<Renderer>();
                foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer == null || renderer.forceRenderingOff)
                        continue;
                    renderers.Add(renderer);
                    renderer.forceRenderingOff = true;
                }

                var go = Instantiate(prefab, transform, false);
                go.name = ObjName;
                var data = GetComponent<BulletSkinData>();
                if (data == null) data = gameObject.AddComponent<BulletSkinData>();
                data.Renderers = [.. renderers];
            }
            Destroy(this);
        }
    }
}
