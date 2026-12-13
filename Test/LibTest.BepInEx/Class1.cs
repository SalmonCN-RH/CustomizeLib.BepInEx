using BepInEx;
using BepInEx.Unity.IL2CPP;
using CustomizeLib.BepInEx;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;

[assembly: CuLibLoad]
namespace LibTest.BepInEx
{
    public class Core : ILoadTask
    {
        public void OnLoad()
        {

        }
    }

    //public class MyBrainBehaviour : MonoBehaviour
    //{
    //    public void OnTriggerEnter2D(Collider2D collision)
    //    {
    //        if (collision != null && collision.TryGetComponent<Zombie>(out var zombie) && zombie != null)
    //        {
    //            var brain = GetComponent<Brain>();
    //            if (zombie.theZombieRow == brain.theRow)
    //            {
    //                brain.theHealth = 1;
    //            }
    //        }
    //    }
    //}

    //[HarmonyPatch(typeof(Brain))]
    //public static class BrainPatch
    //{
    //    [HarmonyPatch(nameof(Brain.Awake))]
    //    [HarmonyPostfix]
    //    public static void PostAwake(Brain __instance)
    //    {
    //        __instance.AddComponent<MyBrainBehaviour>();
    //    }
    //}

}
