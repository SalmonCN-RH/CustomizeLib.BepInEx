using BepInEx.Unity.IL2CPP.Utils.Collections;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        public static Il2CppSystem.Collections.IEnumerator Il2Cpp(this IEnumerator enumerator) =>
            enumerator.WrapToIl2Cpp();
        public static IEnumerator Managed(this Il2CppSystem.Collections.IEnumerator enumerator) =>
            enumerator.WrapToManaged();
    }
}
