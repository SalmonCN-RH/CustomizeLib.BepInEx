using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class Asm
        {
            /// <summary>
            /// 隔离的 <see cref="AssemblyLoadContext"/>, 从宿主程序集的嵌入资源加载 DLL
            /// 支持同名程序集多版本共存, 并可配置"嵌入优先 / 默认优先"的依赖解析策略
            /// </summary>
            /// <param name="hostAssembly">承载嵌入资源的程序集</param>
            /// <param name="alcName">ALC 名称（诊断用）, 默认 "EmbeddedResourceLoadContext"</param>
            /// <param name="hostName">资源名前缀所用的宿主名, 默认取 <paramref name="hostAssembly"/> 的简单名</param>
            /// <param name="preferDefault">为 <c>true</c> 时默认 ALC 有同名程序集则优先用默认版本; 默认 <c>false</c>（嵌入优先）</param>
            /// <param name="resourcePrefixes">资源名的额外前缀（如 "Resources."）, 默认 <c>["Resources."]</c>; 传 <c>[""]</c> 表示只匹配无前缀形式</param>
            public sealed class EmbeddedResourceLoadContext(
                Assembly hostAssembly,
                string alcName = null!,
                string hostName = null!,
                bool preferDefault = false,
                string[] resourcePrefixes = null!) : 
                AssemblyLoadContext(alcName ?? "EmbeddedResourceLoadContext", isCollectible: false)
            {
                /// <summary>
                /// 隔离的 <see cref="AssemblyLoadContext"/>, 从调用方程序集的嵌入资源加载 DLL, 
                /// 支持同名程序集多版本共存, 并可配置"嵌入优先 / 默认优先"的依赖解析策略
                /// </summary>
                /// <param name="alcName">ALC 名称（诊断用）, 默认 "EmbeddedResourceLoadContext"</param>
                /// <param name="hostName">资源名前缀所用的宿主名, 默认取调用方程序集的简单名</param>
                /// <param name="preferDefault">为 <c>true</c> 时默认 ALC 有同名程序集则优先用默认版本; 默认 <c>false</c>（嵌入优先）</param>
                /// <param name="resourcePrefixes">资源名的额外前缀（如 "Resources."）, 默认 <c>["Resources."]</c>; 传 <c>[""]</c> 表示只匹配无前缀形式</param>
                public EmbeddedResourceLoadContext(
                    string alcName = null!,
                    string hostName = null!,
                    bool preferDefault = false,
                    string[] resourcePrefixes = null!)
                    : this(Assembly.GetCallingAssembly(), alcName, hostName, preferDefault, resourcePrefixes) { }

                /// <summary>
                /// 默认额外前缀空前缀无需列出, FindResourceName 会无条件先试一次
                /// </summary>
                private static readonly string[] DefaultResourcePrefixes = ["Resources."];

                private readonly Assembly _host = hostAssembly ?? throw new ArgumentNullException(nameof(hostAssembly));
                private readonly Dictionary<string, Assembly> _loaded = new(StringComparer.OrdinalIgnoreCase);
                private readonly object _sync = new();
                private readonly string _hostName = hostName;
                private readonly bool _preferDefault = preferDefault;
                private readonly string[] _resourcePrefixes = resourcePrefixes is { Length: > 0 }
                    ? resourcePrefixes
                    : DefaultResourcePrefixes;
                private readonly HashSet<string> _defaultMiss = new(StringComparer.OrdinalIgnoreCase);

                private string HostName => _hostName ?? _host.GetName().Name!;

                /// <summary>
                /// 一次性把多个嵌入程序集加载进本 ALC
                /// 参数可以是简单名（"LibCpp2IL"）, 也可以自带前缀（"Resources.LibCpp2IL"）
                /// </summary>
                public IReadOnlyList<Assembly> LoadEmbedded(params string[] simpleNames)
                {
                    var list = new List<Assembly>(simpleNames.Length);
                    foreach (var n in simpleNames)
                        list.Add(LoadOne(n));
                    return list;
                }

                /// <summary>
                /// 按名加载单个嵌入程序集名字可以是简单名, 也可以带前缀
                /// </summary>
                public Assembly LoadOne(string simpleName)
                {
                    lock (_sync)
                    {
                        if (_loaded.TryGetValue(simpleName, out var cached))
                            return cached;
                    }

                    string? resourceName = FindResourceName(simpleName)
                        ?? throw new FileNotFoundException(
                            $"Can't find embedded resource for \"{simpleName}\" " +
                            $"(host=\"{HostName}\", prefixes=[{string.Join(", ", _resourcePrefixes)}])\n" +
                            $"Existing resources:\n " +
                            string.Join("\n  ", _host.GetManifestResourceNames()));

                    using Stream stream = _host.GetManifestResourceStream(resourceName)!;
                    using var buffer = new MemoryStream();
                    stream.CopyTo(buffer);
                    buffer.Position = 0;

                    lock (_sync)
                    {
                        if (_loaded.TryGetValue(simpleName, out var existing))
                            return existing;

                        Assembly asm = LoadFromStream(buffer);

                        // 用程序集真实简单名登记, 保证 Load() 回调能命中
                        string realName = asm.GetName().Name!;
                        _loaded[realName] = asm;
                        if (!string.Equals(realName, simpleName, StringComparison.OrdinalIgnoreCase))
                            _loaded[simpleName] = asm; // 保留传入名作为别名

                        return asm;
                    }
                }

                protected override Assembly Load(AssemblyName assemblyName)
                {
                    if (assemblyName?.Name == null)
                        return null!;

                    // ① 显式加载过的优先
                    lock (_sync)
                    {
                        if (_loaded.TryGetValue(assemblyName.Name, out var cached))
                            return cached;
                    }

                    // ② preferDefault：默认上下文有就交回默认
                    if (_preferDefault && CanDefaultResolve(assemblyName))
                        return null!;

                    // ③ 嵌入资源里有就从本 ALC 加载
                    if (FindResourceName(assemblyName.Name) == null)
                        return null!;

                    return LoadOne(assemblyName.Name);
                }

                /// <summary>
                /// 按前缀数组解析资源名总是先试"直接拼接", 再依次尝试每个前缀
                /// </summary>
                private string? FindResourceName(string name)
                {
                    string fileName = name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                        ? name
                        : name + ".dll";

                    // ① 直接拼接：兼容 name 自带前缀（"Resources.LibCpp2IL"）
                    string direct = $"{HostName}.{fileName}";
                    if (_host.GetManifestResourceStream(direct) != null)
                        return direct;

                    // ② 逐个前缀尝试
                    foreach (var prefix in _resourcePrefixes)
                    {
                        if (string.IsNullOrEmpty(prefix))
                            continue; // 空前缀已被 ① 覆盖

                        string candidate = $"{HostName}.{prefix}{fileName}";
                        if (_host.GetManifestResourceStream(candidate) != null)
                            return candidate;
                    }

                    return null;
                }

                private bool CanDefaultResolve(AssemblyName assemblyName)
                {
                    string name = assemblyName.Name!;

                    lock (_sync)
                    {
                        if (_defaultMiss.Contains(name))
                            return false;
                    }

                    foreach (var asm in Default.Assemblies)
                    {
                        if (string.Equals(asm.GetName().Name, name, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }

                    try
                    {
                        _ = Default.LoadFromAssemblyName(assemblyName);
                        return true;
                    }
                    catch (FileNotFoundException)
                    {
                        lock (_sync) _defaultMiss.Add(name);
                        return false;
                    }
                    catch (FileLoadException)
                    {
                        lock (_sync) _defaultMiss.Add(name);
                        return false;
                    }
                }
            }

            /// <summary>
            /// 从宿主程序集的嵌入资源加载一个托管 DLL 到当前 ALC（通常是默认 ALC）
            /// 资源名查找规则：先试 "HostName.Name.dll", 再依次试 "HostName.{prefix}Name.dll"
            /// 若需要隔离、同名多版本共存或依赖链自动从嵌入资源解析, 请改用 <see cref="EmbeddedResourceLoadContext"/>
            /// 注意：本方法不做缓存, 同一资源多次调用会加载出多个程序集实例; 如需缓存请由调用方自行持有结果
            /// </summary>
            /// <param name="name">简单名（"LibCpp2IL"）或自带前缀（"Resources.LibCpp2IL"）</param>
            /// <param name="hostAssembly">承载嵌入资源的程序集; 默认取调用方程序集</param>
            /// <param name="hostName">资源名前缀所用的宿主名; 默认取 <paramref name="hostAssembly"/> 的简单名</param>
            /// <param name="resourcePrefixes">额外前缀, 默认 <c>["Resources."]</c>; 传 <c>[""]</c> 表示只匹配无前缀形式</param>
            public static Assembly LoadEmbeddedResource(
                string name,
                Assembly? hostAssembly = null,
                string? hostName = null,
                string[]? resourcePrefixes = null)
            {
                hostAssembly ??= Assembly.GetCallingAssembly();
                hostName ??= hostAssembly.GetName().Name!;
                string[] prefixes = resourcePrefixes is { Length: > 0 } ? resourcePrefixes : ["Resources."];

                string fileName = name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                    ? name
                    : name + ".dll";

                Stream? stream = hostAssembly.GetManifestResourceStream($"{hostName}.{fileName}");

                if (stream == null)
                {
                    foreach (var prefix in prefixes)
                    {
                        if (string.IsNullOrEmpty(prefix))
                            continue;

                        stream = hostAssembly.GetManifestResourceStream($"{hostName}.{prefix}{fileName}");
                        if (stream != null)
                            break;
                    }
                }

                if (stream == null)
                    throw new FileNotFoundException(
                        $"Can't find embedded resource for \"{name}\" " +
                        $"(host=\"{hostName}\", prefixes=[{string.Join(", ", prefixes)}])\n" +
                        $"Existing resources:\n " +
                        string.Join("\n  ", hostAssembly.GetManifestResourceNames()));

                using (stream)
                {
                    using var buffer = new MemoryStream();
                    stream.CopyTo(buffer);
                    return Assembly.Load(buffer.ToArray());
                }
            }
        }
    }
}
