using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal static class RegHelper
    {
        internal static GameAppEvent RegisterTime => GameAppEvent.PostStart | GameAppEvent.ExecuteWhenFirst;
        internal static GameAppEvent LateRegisterTime => GameAppEvent.PostStart | GameAppEvent.ExecuteWhenFirst;

        /// <summary>
        /// 通过特性注册
        /// </summary>
        /// <typeparam name="TAttr">特性</typeparam>
        /// <typeparam name="TTarget">成员类型</typeparam>
        /// <param name="callback">注册回调</param>
        /// <param name="skipExceptions">不输出哪些异常</param>
        internal static void RegisterByAttr<TAttr, TTarget>(Action<TAttr, TTarget> callback, IEnumerable<Type> skipExceptions) where TAttr : Attribute
        {
            foreach (var type in Utils.Type.GetAllTypes(Utils.Type.GetAllAssemblies()))
            {
                // 属性/字段注册
                try
                {
                    var targetType = typeof(TTarget);

                    // 字段
                    {
                        var fields = type.GetFields(Utils.Type.DefaultDeclaredOnly).Where(f => f.GetCustomAttribute<TAttr>() != null).
                                        Select(f => (f, f.GetCustomAttribute<TAttr>()!));
                        foreach (var (field, attr) in fields)
                        {
                            if (field.FieldType != targetType)
                            {
                                Logger.LogWarning($"The {field.Name} field of type {field.DeclaringType} has the {typeof(TAttr)} attribute, but its type is not {targetType}, it's {field.FieldType}");
                                continue;
                            }
                            if (!field.IsStatic)
                            {
                                Logger.LogWarning($"The field {field.Name} of type {field.DeclaringType} is not static");
                                continue;
                            }

                            var value = (TTarget)field.GetValue(null)!;
                            callback.Invoke(attr, value);
                        }
                    }

                    // 属性
                    {
                        var properties = type.GetProperties(Utils.Type.DefaultDeclaredOnly).Where(p => p.GetCustomAttribute<TAttr>() != null).
                                            Select(f => (f, f.GetCustomAttribute<TAttr>()!));
                        foreach (var (prop, attr) in properties)
                        {
                            if (prop.PropertyType != targetType)
                            {
                                Logger.LogWarning($"The {prop.Name} field of type {prop.DeclaringType} has the {typeof(TAttr)} attribute, but its type is not {targetType}, it's {prop.PropertyType}");
                                continue;
                            }
                            if (!((prop.GetGetMethod(true)?.IsStatic ?? false) || (prop.GetSetMethod(true)?.IsStatic ?? false)))
                            {
                                Logger.LogWarning($"The property {prop.Name} of type {prop.DeclaringType} is not static");
                                continue;
                            }
                            if (!prop.CanRead)
                            {
                                Logger.LogWarning($"The property {prop.Name} of type {prop.DeclaringType} cannot read");
                                continue;
                            }

                            var value = (TTarget)prop.GetValue(null)!;
                            callback.Invoke(attr, value);
                        }
                    }
                }
                catch (Exception e)
                {
                    if (!skipExceptions.Contains(e.GetType()))
                        Utils.Exception.FormatAndLogException(e);
                }
            }
        }

        /// <summary>
        /// 通过特性注册, 不输出类型为 <see cref="TypeLoadException"/> 的异常
        /// </summary>
        /// <typeparam name="TAttr">特性</typeparam>
        /// <typeparam name="TTarget">成员类型</typeparam>
        /// <param name="callback">注册回调</param>
        internal static void RegisterByAttr<TAttr, TTarget>(Action<TAttr, TTarget> callback) where TAttr : Attribute =>
            RegisterByAttr(callback, [typeof(TypeLoadException)]);

        /// <summary>
        /// 通过接口注册
        /// </summary>
        /// <param name="interfaceType">接口类型</param>
        /// <param name="callback">注册回调</param>
        /// <param name="skipExceptions">不输出哪些异常</param>
        internal static void RegisterByInterface(Type interfaceType, Action<Type, Type?> callback, IEnumerable<Type> skipExceptions) 
        {
            foreach (var type in IModData.GetAll(interfaceType))
            {
                // 接口注册
                try
                {
                    var impl = type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == interfaceType);
                    if (impl == null)
                    {
                        Logger.LogWarning($"Type {type} can't find an implementation for interface {interfaceType}");
                        continue;
                    }

                    callback.Invoke(type, impl);
                }
                catch (Exception e)
                {
                    if (!skipExceptions.Contains(e.GetType()))
                        Utils.Exception.FormatAndLogException(e);
                }
            }
        }

        /// <summary>
        /// 通过接口注册
        /// </summary>
        /// <param name="interfaceType">接口类型</param>
        /// <param name="callback">注册回调</param>
        internal static void RegisterByInterface(Type interfaceType, Action<Type, Type?> callback) =>
            RegisterByInterface(interfaceType, callback, []);
    }
}
