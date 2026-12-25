using Il2CppInterop.Runtime.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal class BulletSkinData : MonoBehaviour
    {
        [HideFromIl2Cpp]
        internal Renderer[]? Renderers { get; set; } = null;
        [HideFromIl2Cpp]
        internal GameObject? SkinObject { get; set; } = null;
        [HideFromIl2Cpp]
        internal GameObject? Shadow { get; set; } = null;

        internal void Restore(Bullet bullet)
        {
            if (Renderers != null)
            {
                foreach (var renderer in Renderers)
                    if (renderer != null) renderer.forceRenderingOff = false;
                Renderers = null;
                if (Shadow != null)
                    bullet.shadow = Shadow.transform;
            }

            SkinObject = null;
            Shadow = null;
        }
    }
}
