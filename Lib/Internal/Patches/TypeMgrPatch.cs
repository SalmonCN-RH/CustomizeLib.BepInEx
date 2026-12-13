using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Patches
{
    [HarmonyPatch]
    internal static class TypeMgrPatch
    {
        [HarmonyTargetMethods]
        internal static IEnumerable<MethodBase> GetTargetMethods()
        {
            return Utils.Type.GetAllMethods([typeof(TypeMgr)], Utils.Type.DefaultDeclaredOnly, (info) =>
            {
                var parameters = info.GetParameters();
                return parameters.Length == 1 && (parameters[0].ParameterType == typeof(PlantType) || parameters[0].ParameterType == typeof(ZombieType)) &&
                        info.ReturnType == typeof(bool);
            });
        }

        internal static void Postfix(MethodBase __originalMethod, object __0, ref bool __result)
        {
            if (__0 is PlantType pt && !__result)
            {
                __result |= Variables.PlantDatas.Value.GetValueOrDefault(pt, []).Contains(__originalMethod.Name);
            }
            else if (__0 is ZombieType zt && !__result)
            {
                __result |= Variables.ZombieDatas.Value.GetValueOrDefault(zt, []).Contains(__originalMethod.Name); 
            }
        }
    }
}
