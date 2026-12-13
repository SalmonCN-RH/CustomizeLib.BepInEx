using AssetRipper.Primitives;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Hook;
using Cpp2IL.Core;
using Cpp2IL.Core.Api;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Runtime;
using Il2CppInterop.Runtime.Runtime.VersionSpecific.Class;
using LibCpp2IL.Logging;
using Microsoft.Extensions.Logging;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using NativeILHook;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Test
{
    public delegate float getProp(IntPtr @this);
    public delegate void OnClickDelegate(IntPtr @this, IntPtr mouse, IntPtr method);
    public delegate void AttrDelegate(IntPtr plant, IntPtr method);
    internal struct FeatureTest_Load : ILoadTask
    {
        public static VTableHookUtils<AttrDelegate> attr_utils;
        public static VTableHookUtils<AttrDelegate> attr_utils2;
        public static VTableHookUtils<OnClickDelegate> click_utils;

        public static async Task WaitTask()
        {
            while (true)
            {
                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    try
                    {
                        Logger.LogInfo("enable");
                        _ = IVTableHook.CreateAndApply(Utils.VTableHook.GetVirtualMethodDerived<Plant>(nameof(Plant.AttributeEvent)), out attr_utils, AttrHook);
                        _ = IVTableHook.CreateAndApply(Utils.VTableHook.GetVirtualMethodDerived<Plant>(nameof(Plant.AttributeEvent)), out attr_utils2, AttrHook2);
                        _ = IVTableHook.CreateAndApply(Utils.VTableHook.GetVirtualMethodDerived<Plant>(nameof(Plant.OnClicked)), out click_utils, ClickHook);
                    }
                    catch (Exception e)
                    {
                        Utils.Exception.FormatAndLogException(e);
                    }
                    break;
                }

                await UniTask.Delay(1, cancellationToken: Il2CppSystem.Threading.CancellationToken.None);
            }
        }

        public static void AttrHook(IntPtr plant, IntPtr method)
        {
            Logger.LogWarning("attr hook run");
            attr_utils.CallCurrent([plant, method]);
        }

        public static void AttrHook2(IntPtr plant, IntPtr method)
        {
            Logger.LogWarning("attr hook run 2");
            attr_utils2.CallCurrent([plant, method]);
        }

        public static void ClickHook(IntPtr plant, IntPtr mouse, IntPtr method)
        {
            Logger.LogWarning("click hook run");
            click_utils.CallCurrent([plant, mouse, method]);
        }

        public static int GetSize(Type type)
        {
            // 获取 Unsafe.SizeOf<T> 方法
            var method = typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf), BindingFlags.Public | BindingFlags.Static);
            // 构造泛型方法 SizeOf<type>
            var genericMethod = method.MakeGenericMethod(type);
            // 调用并返回结果
            return (int)genericMethod.Invoke(null, null);
        }

        readonly void ILoadTask.OnLoad()
        {
            _ = WaitTask();

            IL2CPP.ResolveICall<getProp>("UnityEngine.ParticleSystem/MainModule::get_startDelay_Injected");
        }

        
    }

    [HarmonyPatch(typeof(MelonFume))]
    public static class MelonFumePatch
    {
        [HarmonyPatch(nameof(MelonFume.AttributeEvent))]
        [HarmonyPrefix]
        public static void PreAttributeEvent(MelonFume __instance)
        {
            Logger.LogInfo($"attr on {__instance.thePlantColumn} {__instance.thePlantRow}");
        }
    }
}
