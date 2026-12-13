using HarmonyLib;
using Il2CppInterop.Runtime.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(TravelLookBuff))]
    internal static class TravelLookBuffPatch
    {
        [HarmonyPatch(nameof(TravelLookBuff.OnMouseUpAsButton))]
        [HarmonyPrefix]
        internal static bool PreOnMouseUpAsButton(TravelLookBuff __instance)
        {
            if (RCustomBuffs.ObjToBuff(__instance.buff, out var data))
            {
                DevTools.UpgradeCustomBuff(data.BuffType, data.Id, __instance.transform.parent.parent.GetComponent<TravelLookMenu>().showAll);

                // 更新显示
                var max = Mathf.Max(1, data.MaxLevel);
                var current = DevTools.GetCustomBuffLevel(data.BuffType, data.Id);
                var have = current != 0;
                var showAll = __instance.transform.parent.parent.GetComponent<TravelLookMenu>().showAll;
                if (showAll)
                {
                    __instance.SetText(have);
                    if (current == 0) __instance.SetText($"已关闭");
                    else
                    {
                        if (max == 1) __instance.SetText($"已开启");
                        else __instance.SetText($"已开启（{current}级）");
                    }
                }
                else
                {
                    if (current != max) __instance.SetText($"{current}级");
                    else __instance.SetText($"已满级");
                }
                return false;
            }
            return true;
        }

        [HarmonyPatch(nameof(TravelLookBuff.SetBuff))]
        [HarmonyPostfix]
        internal static void PostSetBuff(TravelLookBuff __instance, Il2CppSystem.Object buff)
        {
            if (!RCustomBuffs.ObjToBuff(buff, out var data)) return;

            // 更新显示
            var max = Mathf.Max(1, data.MaxLevel);
            var current = DevTools.GetCustomBuffLevel(data.BuffType, data.Id);
            var have = current != 0;
            var showAll = __instance.transform.parent.parent.GetComponent<TravelLookMenu>().showAll;
            if (showAll)
            {
                __instance.SetText(have);
                if (current == 0) __instance.SetText($"已关闭");
                else
                {
                    if (max == 1) __instance.SetText($"已开启");
                    else __instance.SetText($"已开启（{current}级）");
                }
            }
            else
            {
                if (current != max) __instance.SetText($"{current}级");
                else __instance.SetText($"已满级");
            }
        }
    }
}
