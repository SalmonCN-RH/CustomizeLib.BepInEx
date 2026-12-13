using HarmonyLib;
using Il2CppSystem.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using RCustomBuffs = CustomizeLib.BepInEx.Internal.Tasks.ModReg.RCustomBuffs;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(AlmanacBuffMenu))]
    internal static class AlmanacBuffMenuPatch
    {
        [HarmonyPatch(nameof(AlmanacBuffMenu.OnToolClick))]
        [HarmonyPrefix]
        public static bool PreOnToolClick(AlmanacBuffMenu __instance, ref UIButton button)
        {
            if (__instance.current == null) return true;
            var buff = __instance.cardInfos[__instance.current].buff;
            if (!RCustomBuffs.ObjToBuff(buff, out var data)) return true;
            bool reset = false; // 重置升级词条
            if (data.MaxLevel != 1)
            {
                var buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
                if (__instance.editMode) // 如果是iz的全选
                {
                    DevTools.UpgradeCustomBuff(data.BuffType, data.Id, true);
                    // 设置文本
                    int level = DevTools.GetCustomBuffLevel(data.BuffType, data.Id);
                    if (level != 0)
                    {
                        buttonText.text = $"已开启（{level}级）";
                        buttonText.color = Color.green;
                    }
                    else
                    {
                        buttonText.text = "已关闭";
                        buttonText.color = Color.white;
                    }
                    // 更新卡片UI的透明度
                    var hasBuff = Lawnf.HasTravelBuff(buff) ? 0f : 1f;
                    __instance.current.GetComponent<Image>().color = new Color(hasBuff, 1f, hasBuff, 1f);
                    return false;
                }
                else
                {
                    reset = DevTools.UpgradeCustomBuff(data.BuffType, data.Id, false);
                    int level = DevTools.GetCustomBuffLevel(data.BuffType, data.Id);
                    if (level >= data.MaxLevel) buttonText.text = "已满级";
                    else buttonText.text = $"{level}级";
                }
            }
            if (reset)
            {
                TravelMgr.Instance.data.advBuffs.Remove(DevTools.GetEnumValByName<AdvBuff>("升级")); // 移除升级
                return false;
            }
            return true;
        }

        [HarmonyPatch(nameof(AlmanacBuffMenu.OnCardClick))]
        [HarmonyPostfix]
        public static void PostOnCardClick(AlmanacBuffMenu __instance, ref AlmanacCardUI card)
        {
            var button = __instance.transform.FindChild("Tool").GetComponent<UIButton>();
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (__instance.current == null || !__instance.cardInfos.ContainsKey(__instance.current)) return;
            var buff = __instance.cardInfos[__instance.current].buff;
            if (RCustomBuffs.ObjToBuff(buff, out var data))
            {
                int level = DevTools.GetCustomBuffLevel(data.BuffType, data.Id);
                if (!__instance.editMode)
                    text.text = (level != data.MaxLevel) ? $"{level}级" : "已满级";
                else
                    if (level == 0)
                    {
                        text.text = "已关闭";
                        text.color = Color.white;
                    }
                    else
                    {
                        text.text = $"已开启（{level}级）";
                        text.color = Color.green;
                    }
            }
        }

        [HarmonyPatch(nameof(AlmanacBuffMenu.InitMenu))]
        [HarmonyPrefix]
        public static void PreInitMenu(AlmanacBuffMenu __instance, out bool __state)
        {
            __state = __instance.inited;
        }

        [HarmonyPatch(nameof(AlmanacBuffMenu.InitMenu))]
        [HarmonyPostfix]
        internal static void PostInitMenu(AlmanacBuffMenu __instance, bool __state)
        {
            if (__state) return;
            static Il2CppSystem.Object Convert(BuffType type, ID id)
            {
                Type enumType;
                switch (type)
                {
                    case BuffType.AdvancedBuff: enumType = typeof(AdvBuff); break;
                    case BuffType.UltimateBuff: enumType = typeof(UltiBuff); break;
                    case BuffType.Debuff: enumType = typeof(TravelDebuff); break;
                    case BuffType.UnlockPlant: enumType = typeof(TravelUnlocks); break;
                    case BuffType.InvestmentBuff: enumType = typeof(InvestBuff); break;
                    default: return null!;
                }
                return Il2CppSystem.Enum.ToObject(enumType.Il2CppType(), id);
            }

            var list = new Il2CppSystem.Collections.Generic.List<AlmanacCardUI>();
            int idx = 0; // 额外的循环计数器
            foreach (var (key, value) in Variables.CustomBuffs.Value)
            {
                var obj = Convert(key.Item1, key.Item2);
                // if (!Lawnf.HasTravelBuff(obj) && !__instance.editMode && AlmanacBuffMenu.lookBuff) continue;
                if (!__instance.editMode && AlmanacBuffMenu.lookBuff) continue;
                value.Icon.TryGetPlantIcon(out var pt);
                value.Icon.TryGetZombieIcon(out var zt);
                var cardInfo = new AlmanacBuffMenu.CardInfo()
                {
                    buff = obj,
                    description = value.Desc,
                    isZombie = key.Item1 == BuffType.Debuff,
                    plantType = pt,
                    zombieType = zt
                };
                __instance.CreateCardUI(cardInfo, list);
                if (__instance.editMode)
                {
                    var hasBuff = Lawnf.HasTravelBuff(obj) ? 0f : 1f;
                    list[idx++].GetComponent<Image>().color = new Color(hasBuff, 1f, hasBuff, 1f);
                }
            }

            var parent = __instance.transform.FindChild("Scroll View/Viewport/Content");
            var button = parent.GetChild(1);
            var customButton = UnityObject.Instantiate(button, parent).gameObject;
            customButton.name = "CustomBuffs";
            customButton.transform.FindChild("TextShadow").GetComponent<TextMeshProUGUI>().text = "二创词条";

            foreach (var cardUI in list)
                cardUI.gameObject.SetActive(false);

            Action action = () =>
            {
                __instance.SetAllCards(false);
                foreach (var cardUI in list)
                    cardUI.gameObject.SetActive(true);
            };
            var unityEvent = new UnityEvent();
            unityEvent.AddListener(action);
            customButton.GetComponent<UIButton>().clickEvent = unityEvent;
        }
    }
}
