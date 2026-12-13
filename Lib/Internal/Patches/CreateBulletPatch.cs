using CustomizeLib.BepInEx.Internal.Components;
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
            var go = __result.gameObject;
            var data = go.GetComponent<BulletSkinData>();
            if (data != null) data.Restore();
            var skinObj = go.transform.Find(BulletSkin.ObjName);
            if (skinObj != null) UnityObject.Destroy(skinObj.gameObject);

            var skin = go.GetComponent<BulletSkin>();
            if (skin == null) skin = go.AddComponent<BulletSkin>();
            skin.Generation = __result.EventGeneration;
            skin.enabled = true;
        }
    }
}
