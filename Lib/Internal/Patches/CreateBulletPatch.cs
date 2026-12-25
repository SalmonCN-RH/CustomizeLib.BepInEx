using CustomizeLib.BepInEx.Internal.Behaviours;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(CreateBullet))]
    internal static class CreateBulletPatch
    {
        [HarmonyPatch(nameof(CreateBullet.SetBullet))]
        [HarmonyPostfix]
        internal static void PostSetBullet(Bullet __result)
        {
            if (__result == null || __result.gameObject == null) return;
            if (!Variables.BulletSkinSet.Value.Contains(__result.theBulletType)) return;

            var go = __result.gameObject;
            var data = go.GetComponent<BulletSkinData>();
            if (data != null)
            {
                var old = data.SkinObject;
                data.Restore(__result);
                if (old != null) UnityObject.Destroy(old.gameObject);
            }

            var skin = go.GetComponent<BulletSkin>();
            if (skin == null) skin = go.AddComponent<BulletSkin>();
            skin.Init(__result);
        }
    }
}
