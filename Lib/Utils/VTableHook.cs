using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class VTableHook
        {
            /// <summary>
            /// 获取类型为 <paramref name="type"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <param name="type">类型</param>
            /// <param name="name">方法名</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethod(System.Type type, string name) =>
                [new(type, Detour.GetMethod(type, name).Slot)];

            /// <summary>
            /// 获取类型为 <typeparamref name="T"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <typeparamref name="T">类型</param>
            /// <param name="name">方法名</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirutalMethod<T>(string name) =>
                GetVirtualMethod(typeof(T), name);

            /// <summary>
            /// 获取基类为 <paramref name="type"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <param name="assemblies">查找的程序集</param>
            /// <param name="type">基类</param>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived(Assembly[] assemblies, System.Type type, string name, bool containBase = true) =>
                [.. Type.GetAllDerivedTypes(assemblies, type, containBase).Select(t => new VTableHookTarget(t, Detour.GetMethod(t, name).Slot))];

            /// <summary>
            /// 获取基类为 <paramref name="type"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <param name="assembly">查找的程序集</param>
            /// <param name="type">基类</param>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived(Assembly assembly, System.Type type, string name, bool containBase = true) =>
                GetVirtualMethodDerived([assembly], type, name, containBase);

            /// <summary>
            /// 获取基类为 <paramref name="type"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/> (在 <paramref name="type"/>.Assembly 中查找)
            /// </summary>
            /// <param name="type">基类</param>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived(System.Type type, string name, bool containBase = true) =>
                GetVirtualMethodDerived([type.Assembly], type, name, containBase);

            /// <summary>
            /// 获取基类为 <typeparamref name="T"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <typeparam name="T">基类</typeparam>
            /// <param name="assemblies">查找的程序集</param>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived<T>(Assembly[] assemblies, string name, bool containBase = true) =>
                GetVirtualMethodDerived(assemblies, typeof(T), name, containBase);

            /// <summary>
            /// 获取基类为 <typeparamref name="T"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/>
            /// </summary>
            /// <typeparam name="T">基类</param>
            /// <param name="assembly">查找的程序集</typeparam>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived<T>(Assembly assembly, string name, bool containBase = true) =>
                GetVirtualMethodDerived(assembly, typeof(T), name, containBase);

            /// <summary>
            /// 获取基类为 <typeparamref name="T"/> 的名为 <paramref name="name"/> 的方法的 <see cref="VTableHookTarget"/> (在 <typeparamref name="T"/>.Assembly 中查找)
            /// </summary>
            /// <typeparam name="T">基类</typeparam>
            /// <param name="name">方法名</param>
            /// <param name="containBase">包含基类</param>
            /// <returns><see cref="VTableHookTarget"/> 形式</returns>
            public static VTableHookTarget[] GetVirtualMethodDerived<T>(string name, bool containBase = true) =>
                GetVirtualMethodDerived(typeof(T), name, containBase);
        }
    }
}
