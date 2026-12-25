//using HarmonyLib;
//using Il2CppInterop.Runtime.Injection;
//using Il2CppInterop.Runtime.Runtime;
//using Il2CppInterop.Runtime.Startup;
//using System.Runtime.InteropServices;

//namespace CustomizeLib.BepInEx.Internal.Tasks.Fix
//{
//    // By AI
//    public struct EnumInjectorFix : IInitTask
//    {
//        private const int CompressedInt32Size = 5;

//        public void OnInit()
//        {
//            var allocOriginal = AccessTools.Method(typeof(EnumInjector), "AllocateNewDefaultValueBlob");
//            var setOriginal = AccessTools.Method(typeof(EnumInjector), "SetFieldDefaultValue");
//            if (allocOriginal == null || setOriginal == null) throw new Exception("Could not find EnumInjector methods to patch (unexpected Il2CppInterop version)");
//            var allocPrefix = AccessTools.Method(typeof(EnumInjectorFix), nameof(AllocateNewDefaultValueBlob_Prefix));
//            var setPrefix = AccessTools.Method(typeof(EnumInjectorFix), nameof(PreSetFieldDefaultValue));
//            EnableInitHarmony.AddPatch(allocOriginal, allocPrefix);
//            EnableInitHarmony.AddPatch(setOriginal, setPrefix);
//        }

//        private static bool UsesCompressedEnumInt32()
//        {
//            var version = Il2CppInteropRuntime.Instance.UnityVersion;
//            return version != null && version >= new Version(2021, 2, 0);
//        }

//        private static bool AllocateNewDefaultValueBlob_Prefix(Il2CppTypeEnum type, ref IntPtr __result)
//        {
//            if (UsesCompressedEnumInt32() &&
//                (type == Il2CppTypeEnum.IL2CPP_TYPE_I4 || type == Il2CppTypeEnum.IL2CPP_TYPE_U4))
//            {
//                __result = Marshal.AllocHGlobal(CompressedInt32Size);
//                return false;
//            }
//            return true;
//        }

//        private static bool PreSetFieldDefaultValue(IntPtr blob, Il2CppTypeEnum type, object value)
//        {
//            if (!UsesCompressedEnumInt32() ||
//                (type != Il2CppTypeEnum.IL2CPP_TYPE_I4 && type != Il2CppTypeEnum.IL2CPP_TYPE_U4))
//                return true;
//            unsafe
//            {
//                byte* destination = (byte*)blob;
//                if (type == Il2CppTypeEnum.IL2CPP_TYPE_I4)
//                    WriteCompressedInt32(destination, Convert.ToInt32(value));
//                else
//                    WriteCompressedUInt32(destination, Convert.ToUInt32(value));
//            }
//            return false;
//        }

//        private static unsafe void WriteCompressedUInt32(byte* destination, uint value)
//        {
//            destination[0] = 0xF0;
//            destination[1] = (byte)value;
//            destination[2] = (byte)(value >> 8);
//            destination[3] = (byte)(value >> 16);
//            destination[4] = (byte)(value >> 24);
//        }

//        private static unsafe void WriteCompressedInt32(byte* destination, int value)
//        {
//            uint encoded = unchecked(((uint)value << 1) ^ (uint)(value >> 31));
//            WriteCompressedUInt32(destination, encoded);
//        }
//    }
//}
