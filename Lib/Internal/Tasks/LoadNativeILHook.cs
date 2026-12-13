//using AssetRipper.Primitives;
//using HarmonyLib;
//using NativeILHook;
//using System;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Linq;
//using System.Reflection;
//using System.Reflection.Emit;
//using System.Text;
//using System.Threading.Tasks;

//namespace CustomizeLib.BepInEx.Internal.Tasks
//{
//    internal struct LoadNativeILHook : IInitTask
//    {
//        public readonly void OnInit() => _ = Init();

//        public static async Task Init()
//        {
//            try
//            {
//                Then();
//            }
//            catch (Exception e)
//            {
//                Utils.Exception.FormatAndLogException(e);
//            }
//        }

//        private static void Then()
//        {
//            //HookRuntime.Init(Process.GetCurrentProcess(), Utils.ILHookUtils.GameAssemblyPath, Utils.ILHookUtils.MetadataPath, new UnityVersion(2022, 3, 62));
//            //var result = HookRuntime.Install(MethodSpec.ByName("Plant::GetDamage"), (ins, ctx) =>
//            //{
//            //    var match = new NativeILHook.CodeMatcher(ins);
//            //    return match.Instructions();
//            //}, new Utils.ILHookUtils.BepInExBackend());
//            //Logger.LogInfo($"{result.Applied} {result.Failed}");
//        }
//    }
//}
