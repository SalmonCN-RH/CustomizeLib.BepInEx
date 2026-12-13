using CustomizeLib.BepInEx.Internal.Mod;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    [AttributeUsage(AttributeTargets.Assembly)]
    public class CuLibLoad : Attribute { }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class RegisterTypeInIl2Cpp(bool logSuccess = true, bool disableErrorMessage = false) : Attribute
    {
        public bool LogSuccess { get; set; } = logSuccess;
        public bool DisableErrorMessage { get; set; } = disableErrorMessage;

        internal static void ProcessAll()
        {
            foreach (var asm in Utils.Type.GetAllAssemblies())
            {
                foreach (var type in Utils.Type.GetAllTypes(asm))
                {
                    var arr = type.GetCustomAttributes(typeof(RegisterTypeInIl2Cpp), inherit: true);
                    if (arr == null || arr.Length <= 0) continue;
                    var attr = (RegisterTypeInIl2Cpp)arr[0];
                    if (attr == null) continue;

                    bool flag = false;
                    if (attr.DisableErrorMessage)
                        Utils.Logger.AddOnLog(args =>
                        {
                            var type = args[3]!.GetType();
                            if ((MSLogLevel)args[1]! == MSLogLevel.Error &&  // 1 是 logLevel
                                type == AccessTools.TypeByName("Microsoft.Extensions.Logging.FormattedLogValues"))
                            {
                                if (type.GetField("_originalMessage", Utils.Type.DefaultDeclaredOnly)!.GetValue(args[3])!.ToString() ==
                                    "Assembly {AssemblyName} is not registered in il2cpp")
                                {
                                    Utils.Logger.RemoveLevel(MSLogLevel.Error);
                                    flag = true;
                                }
                            }
                        });

                    ClassInjector.RegisterTypeInIl2Cpp(type, new()
                    {
                        LogSuccess = attr.LogSuccess
                    });

                    if (attr.DisableErrorMessage && flag)
                        Utils.Logger.AddLevel(MSLogLevel.Error);
                }
            }
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class Inject(Type target, string name, InjectType at, Type[]? args = null) : Attribute
    {
        private static readonly Lazy<Harmony> InjectHarmony = new(() => new($"{ModInfo.Core_GUID}.inject_attr_harmony"));

        public Type Target { get; set; } = target;
        public string Name { get; set; } = name;
        public InjectType At { get; set; } = at;
        public Type[]? Args { get; set; } = args;

        internal static void ProcessAll()
        {
            foreach (var type in Utils.Type.GetAllTypes())
            {
                foreach (var method in type.GetMethods(Utils.Type.DefaultDeclaredOnly))
                {
                    try
                    {
                        var attr = method.GetCustomAttribute<Inject>();
                        if (attr == null) continue;

                        // 处理 patch 方法
                        MethodBase? targetMethod = null;
                        if (attr.Args != null)
                        {
                            if (attr.Name == ".ctor")
                                targetMethod = attr.Target.GetConstructor(AccessTools.all.RemoveStatic(), attr.Args);
                            else if (attr.Name == ".cctor")
                                targetMethod = attr.Target.GetConstructor(AccessTools.all, attr.Args);
                            else
                                targetMethod = attr.Target.GetMethod(attr.Name, AccessTools.all, attr.Args);
                        }
                        else
                        {
                            if (attr.Name == ".ctor") LibLogger.LogError($"If you try to inject a constructor, you need to pass an array of parameter types");
                            else if (attr.Name == ".cctor") LibLogger.LogError($"If you try to inject a constructor, you need to pass an array of parameter types");
                            else
                                targetMethod = attr.Target.GetMethod(attr.Name, AccessTools.all);
                        }

                        if (attr.At == InjectType.Pre)
                            InjectHarmony.Value.Patch(targetMethod, prefix: new(method));
                        else
                            InjectHarmony.Value.Patch(targetMethod, postfix: new(method));
                    }
                    catch (Exception e)
                    {
                        Utils.Exception.FormatAndLogException(e);
                    }
                }
            }
        }
    }
    public enum InjectType
    {
        Pre,
        Post
    }
}
