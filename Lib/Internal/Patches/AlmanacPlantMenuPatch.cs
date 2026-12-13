using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch(typeof(AlmanacPlantMenu))]
    internal static class AlmanacPlantMenuPatch
    {
        [HarmonyPatch(nameof(AlmanacPlantMenu.Awake))]
        [HarmonyPostfix]
        internal static void PostAwake(AlmanacPlantMenu __instance)
        {
            var go = __instance.transform.FindChild("Scroll View/Viewport/Content/LookRedCard").gameObject;
            var newSelect = UnityObject.Instantiate(go, __instance.transform.FindChild("Scroll View/Viewport/Content"));
            Action action = () =>
            {
                Func<PlantType, bool> func = (plantType) => !Enum.IsDefined(plantType);
                __instance.ShowPlants(func);
            };
            UnityEvent unityEvent = new();
            unityEvent.AddListener(action);
            newSelect.GetComponent<UIButton>().clickEvent = unityEvent;
            newSelect.name = "LookCustom";
            newSelect.transform.FindChild("TextShadow").gameObject.GetComponent<TextMeshProUGUI>().text = "二创植物";
            newSelect.transform.localPosition = new Vector3(0f, -44f * newSelect.transform.childCount + 72f, 0f);

            var rect = __instance.transform.FindChild("Scroll View/Viewport/Content").GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(rect.sizeDelta.x,
                rect.sizeDelta.y + 80f);
        }
    }
}
