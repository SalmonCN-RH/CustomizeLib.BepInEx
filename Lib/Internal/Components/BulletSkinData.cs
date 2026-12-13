using Il2CppInterop.Runtime.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components
{
    [RegisterTypeInIl2Cpp]
    internal class BulletSkinData : MonoBehaviour
    {
        [HideFromIl2Cpp]
        internal Renderer[]? Renderers { get; set; } = null;

        internal void Restore()
        {
            if (Renderers != null)
            {
                foreach (var renderer in Renderers)
                    if (renderer != null) renderer.forceRenderingOff = false;
                Renderers = null;
            }
        }
    }
}
