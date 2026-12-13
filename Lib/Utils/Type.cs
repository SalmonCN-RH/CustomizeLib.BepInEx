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
        public static class Type
        {
            private static readonly Lazy<BindingFlags> _Default = new(() => BindingFlags.Default.AddPublic().AddNonPublic().AddStatic().AddInstance());
            /// <summary>
            /// 默认查找的 <see cref="BindingFlags"/> (Public/NonPublic/Static/Instance)
            /// </summary>
            public static BindingFlags DefaultFlag => _Default.Value;

            /// <summary>
            /// 默认查找的 <see cref="BindingFlags"/> (<see cref="DefaultFlag"/> / DeclaredOnly)
            /// </summary>
            public static BindingFlags DefaultDeclaredOnly => _Default.Value | BindingFlags.DeclaredOnly;

            /// <summary>
            /// 获取当前加载的所有程序集
            /// </summary>
            /// <returns>所有程序集</returns>
            public static Assembly[] GetAllAssemblies() => AppDomain.CurrentDomain.GetAssemblies();

            /// <summary>
            /// 获取当前已加载的程序集中所有类型
            /// </summary>
            /// <returns>所有类型</returns>
            public static System.Type[] GetAllTypes() => GetAllTypes(GetAllAssemblies());

            /// <summary>
            /// 获取程序集内的所有类型
            /// </summary>
            /// <param name="assemblies">程序集</param>
            /// <returns>所有类型</returns>
            public static System.Type[] GetAllTypes(Assembly[] assemblies)
            {
                var res = new List<System.Type>();
                foreach (var assembly in assemblies)
                    res.AddRange(GetAllTypes(assembly));
                return [.. res];
            }

            /// <summary>
            /// 获取程序集内的所有类型
            /// </summary>
            /// <param name="assembly">程序集</param>
            /// <returns>所有类型</returns>
            public static System.Type[] GetAllTypes(Assembly assembly)
            {
                try
                {
                    return assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    if (ex.Types != null)
                        return [.. ex.Types.Where(t => t != null).Select(t => t!)];
                    return [];
                }
            }

            /// <summary>
            /// 判断 <paramref name="type"/> 是否是 <paramref name="baseType"/> 的子类
            /// </summary>
            /// <param name="type">类型</param>
            /// <param name="baseType">基类</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns><paramref name="type"/> 是否是 <paramref name="baseType"/> 的子类</returns>
            public static bool IsSubTypeOf(System.Type type, System.Type baseType, bool containBase = true)
            {
                if (type == null || baseType == null) return false;
                if (baseType.IsGenericTypeDefinition)
                {
                    bool Matches(System.Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == baseType;

                    if (Matches(type))
                    {
                        if (type.IsGenericTypeDefinition && type == baseType)
                            return containBase;
                        return true;
                    }

                    if (baseType.IsInterface)
                    {
                        foreach (var iface in type.GetInterfaces())
                        {
                            if (Matches(iface))
                                return true;
                        }
                        return false;
                    }
                    else
                    {
                        var iter = type.BaseType;
                        while (iter != null && iter != typeof(object))
                        {
                            if (Matches(iter))
                                return true;
                            iter = iter.BaseType;
                        }
                        return false;
                    }
                }
                else
                {
                    if (containBase)
                        return baseType.IsAssignableFrom(type);
                    else
                        return baseType.IsAssignableFrom(type) && type != baseType;
                }
            }

            /// <summary>
            /// 获取所有派生类型
            /// </summary>
            /// <param name="assembly">程序集</param>
            /// <param name="baseType">基类</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes(Assembly assembly, System.Type baseType, bool containBase = true) =>
                GetAllDerivedTypes([assembly], baseType, containBase);

            /// <summary>
            /// 获取所有派生类型
            /// </summary>
            /// <typeparam name="TBase">基类</typeparam>
            /// <param name="assembly">程序集</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes<TBase>(Assembly assembly, bool containBase = true) =>
                GetAllDerivedTypes([assembly], typeof(TBase), containBase);

            /// <summary>
            /// 获取所有派生类型
            /// </summary>
            /// <typeparam name="TBase">基类</typeparam>
            /// <param name="assemblies">程序集</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes<TBase>(Assembly[] assemblies, bool containBase = true) =>
                GetAllDerivedTypes(assemblies, typeof(TBase), containBase);

            /// <summary>
            /// 获取所有派生类型 (在 <paramref name="baseType"/>.Assembly 里搜索)
            /// </summary>
            /// <param name="baseType">基类</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes(System.Type baseType, bool containBase = true) =>
                GetAllDerivedTypes([baseType.Assembly], baseType, containBase);

            /// <summary>
            /// 获取所有派生类型 (在 <typeparamref name="TBase"/>.Assembly 里搜索)
            /// </summary>
            /// <typeparam name="TBase">基类</typeparam>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes<TBase>(bool containBase = true) =>
                GetAllDerivedTypes([typeof(TBase).Assembly], typeof(TBase), containBase);

            /// <summary>
            /// 获取所有派生类型
            /// </summary>
            /// <param name="assemblies">程序集</param>
            /// <param name="baseType">基类</param>
            /// <param name="containBase">是否包含基类</param>
            /// <returns>所有派生类</returns>
            public static System.Type[] GetAllDerivedTypes(Assembly[] assemblies, System.Type baseType, bool containBase = true) =>
                [.. GetAllTypes(assemblies).Where(t => IsSubTypeOf(t, baseType, containBase))];

            /// <summary>
            /// 获取 <paramref name="types"/> 里的每个 <see cref="System.Type"/> 的方法
            /// </summary>
            /// <param name="types">类型</param>
            /// <param name="flags"><see cref="BindingFlags"/> 过滤器</param>
            /// <returns>所有方法</returns>
            public static MethodInfo[] GetAllMethods(System.Type[] types, BindingFlags flags)
            {
                var res = new List<MethodInfo>();
                foreach (var t in types) res.AddRange(t.GetMethods(flags));
                return [.. res];
            }

            /// <summary>
            /// 获取 <paramref name="types"/> 里的每个 <see cref="System.Type"/> 的方法 (按默认搜索条件)
            /// </summary>
            /// <param name="types"></param>
            /// <returns>所有方法</returns>
            public static MethodInfo[] GetAllMethods(System.Type[] types) =>
                GetAllMethods(types, DefaultFlag);

            /// <summary>
            /// 获取 <paramref name="types"/> 里所有符合 <paramref name="filter"/> 的方法
            /// </summary>
            /// <param name="types">类型</param>
            /// <param name="filter">过滤器</param>
            /// <returns>符合条件的方法</returns>
            public static MethodInfo[] GetAllMethods(System.Type[] types, BindingFlags flags, Func<MethodInfo, bool> filter) =>
                [.. GetAllMethods(types, flags).Where(filter.Invoke)];

            /// <summary>
            /// 获取 <paramref name="types"/> 里所有符合 <paramref name="filter"/> 的方法
            /// </summary>
            /// <param name="types">类型</param>
            /// <param name="filter">过滤器</param>
            /// <returns>符合条件的方法</returns>
            public static MethodInfo[] GetAllMethods(System.Type[] types, Func<System.Type, (MethodInfo? info, bool exist)> filter) =>
                [.. types.Where(t => filter.Invoke(t).exist).Select(t => filter(t).info!)];

            /// <summary>
            /// 获取方法
            /// </summary>
            /// <param name="type">类型</param>
            /// <param name="name">名字</param>
            /// <param name="flags">过滤器</param>
            /// <returns>(方法, 是否存在)</returns>
            public static (MethodInfo? info, bool exist) TryGetMethodWithFlag(System.Type type, string name, BindingFlags flags)
            {
                var method = TryGetMethod(type, name, flags);
                return (method, method != null);
            }

            /// <summary>
            /// 获取 <paramref name="type"/> 中所有拥有特性 <paramref name="attribute"/> 的成员
            /// </summary>
            /// <typeparam name="TMember">成员类型</typeparam>
            /// <param name="type">类型</param>
            /// <param name="attribute">特性类</param>
            /// <param name="get">获取方法</param>
            /// <param name="inherit">是否继承</param>
            /// <returns>成员列表</returns>
            public static IEnumerable<TMember> GetAttrWith<TMember>(System.Type type, System.Type attribute, Func<System.Type, IEnumerable<TMember>> get, bool inherit = false)
                where TMember : MemberInfo =>
                GetAttrWith(type.ToIEnumerable(), attribute, get, inherit);

            /// <summary>
            /// 获取 <paramref name="types"/> 中所有拥有特性 <typeparamref name="TAttribute"/> 的成员
            /// </summary>
            /// <typeparam name="TMember">成员类型</typeparam>
            /// <param name="types">类型列表</param>
            /// <typeparam name="TAttribute">特性类</typeparam>
            /// <param name="get">获取方法</param>
            /// <param name="inherit">是否继承</param>
            /// <returns>成员列表</returns>
            public static IEnumerable<TMember> GetAttrWith<TMember, TAttribute>(IEnumerable<System.Type> types, Func<System.Type, IEnumerable<TMember>> get, bool inherit = false)
                where TMember : MemberInfo where TAttribute : Attribute =>
                GetAttrWith(types, typeof(TAttribute), get, inherit);

            /// <summary>
            /// 获取 <paramref name="type"/> 中所有拥有特性 <typeparamref name="TAttribute"/> 的成员
            /// </summary>
            /// <typeparam name="TMember">成员类型</typeparam>
            /// <param name="type">类型</param>
            /// <typeparam name="TAttribute">特性类</typeparam>
            /// <param name="get">获取方法</param>
            /// <param name="inherit">是否继承</param>
            /// <returns>成员列表</returns>
            public static IEnumerable<TMember> GetAttrWith<TMember, TAttribute>(System.Type type, Func<System.Type, IEnumerable<TMember>> get, bool inherit = false)
                where TMember : MemberInfo where TAttribute : Attribute =>
                GetAttrWith(type.ToIEnumerable(), typeof(TAttribute), get, inherit);

            /// <summary>
            /// 获取 <paramref name="types"/> 中所有拥有特性 <paramref name="attribute"/> 的成员
            /// </summary>
            /// <typeparam name="TMember">成员类型</typeparam>
            /// <param name="types">类型列表</param>
            /// <param name="attribute">特性类</param>
            /// <param name="get">获取方法</param>
            /// <param name="inherit">是否继承</param>
            /// <returns>成员列表</returns>
            public static IEnumerable<TMember> GetAttrWith<TMember>(IEnumerable<System.Type> types, System.Type attribute, Func<System.Type, IEnumerable<TMember>> get, bool inherit = false) where TMember : MemberInfo =>
                types.SelectMany(get).Where(m => m.IsDefined(attribute, inherit));

            /// <summary>
            /// 获取方法列表
            /// </summary>
            /// <param name="type">类型</param>
            /// <param name="name">名称 (.ctor = 构造函数)</param>
            /// <param name="genericArgCount">泛型方法数</param>
            /// <param name="paramTypes">参数列表</param>
            /// <param name="flags">搜索条件</param>
            /// <remarks>
            /// <para> <paramref name="name"/> = .ctor: 搜索构造函数 </para>
            /// <para> <paramref name="name"/> =  null: 搜索所有方法 </para>
            /// <para> <paramref name="paramTypes"/> : 元素为 null 时, 代表此位置可为任意类型 </para>
            /// </remarks>
            /// <returns>方法列表</returns>
            public static MethodBase[] GetMethods(
                System.Type type,
                string? name = null,
                int? genericArgCount = null,
                System.Type?[]? paramTypes = null,
                BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            {
                IEnumerable<MethodBase> src = [];
                if (name == null)
                    src = type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags));
                else if (name == ".ctor")
                    src = type.GetConstructors(flags);
                else
                    src = type.GetMethods(flags).Where(m => m.Name == name);

                var result = src.Where(m =>
                {
                    if (genericArgCount != null && m is MethodInfo mi && (mi.IsGenericMethod ? mi.GetGenericArguments().Length : 0) != genericArgCount)
                        return false;

                    if (paramTypes != null)
                    {
                        var paramArr = m.GetParameters();
                        if (paramArr.Length != paramTypes.Length) return false;
                        for (int i = 0; i < paramArr.Length; ++i)
                        {
                            // continue = 符合条件
                            // return false = 不符合条件
                            var target = paramTypes[i];
                            var real = paramArr[i].ParameterType;
                            if (target == null) continue;
                            if (real == target) continue;
                            if (target.IsGenericTypeDefinition && real.IsGenericType && real.GetGenericTypeDefinition() == target) continue;
                            return false;
                        }
                    }

                    return true;
                }).ToArray();

                return result.Length > 0 ? result : [];
            }

            public static MethodInfo? TryGetMethod(System.Type type, string name, BindingFlags flags) => type.GetMethod(name, flags);
            public static bool HasMethod(System.Type type, string name, BindingFlags flags) => TryGetMethod(type, name, flags) != null;
        }
    }
}
