using System.Reflection;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class AssetBundle
        {
            /// <summary>
            /// 获取嵌入dll里的ab包
            /// </summary>
            /// <param name="assembly">要获取ab包的dll</param>
            /// <param name="name">名称</param>
            /// <param name="logSuccess">显示成功消息</param>
            /// <returns>ab包</returns>
            /// <exception cref="ArgumentException"></exception>
            public static UnityEngine.AssetBundle GetAssetBundle(Assembly assembly, string name, bool logSuccess = false)
            {
                try
                {
                    if (Internal.Variables.LoadedAssetBundles.Value.TryGetValue(name, out var assetBundle))
                    {
                        if (logSuccess) LibLogger.LogInfo($"Successfully load AssetBundle {name}.");
                        return assetBundle;
                    }
                    using Stream stream =
                        assembly.GetManifestResourceStream(assembly.FullName!.Split(",")[0] + "." + name) ??
                        assembly.GetManifestResourceStream(name)!;
                    using MemoryStream memStream = new();
                    stream.CopyTo(memStream);
                    var ab = UnityEngine.AssetBundle.LoadFromMemory(memStream.ToArray());
                    ArgumentNullException.ThrowIfNull(ab);
                    if (logSuccess) LibLogger.LogInfo($"Successfully load AssetBundle {name}.");
                    Internal.Variables.LoadedAssetBundles.Value.Add(name, ab);
                    return ab;
                }
                catch (System.Exception e)
                {
                    throw new ArgumentException($"Failed to load {name} \n{e}");
                }
            }

            /// <summary>
            /// 获取嵌入dll里的ab包 (调用方dll)
            /// </summary>
            /// <param name="name">名称</param>
            /// <param name="logSuccess">显示成功消息</param>
            /// <returns>ab包</returns>
            /// <exception cref="ArgumentException"></exception>
            public static UnityEngine.AssetBundle GetAssetBundle(string name, bool logSuccess = false) => GetAssetBundle(Assembly.GetCallingAssembly(), name, logSuccess);

            /// <summary>
            /// 获取嵌入dll里的ab包 (仅有一个嵌入的资源时)
            /// </summary>
            /// <param name="assembly">要获取ab包的dll</param>
            /// <param name="logSuccess">显示成功消息</param>
            /// <returns>ab包</returns>
            /// <exception cref="ArgumentException"><paramref name="assembly"/> 拥有超过1个嵌入的资源时抛出</exception>
            public static UnityEngine.AssetBundle GetAssetBundle(Assembly assembly, bool logSuccess = false)
            {
                var names = assembly.GetManifestResourceNames();
                if (names.Length != 1) throw new ArgumentException($"The assembly {assembly} has zero or more embedded resources");
                return GetAssetBundle(assembly, assembly.GetManifestResourceNames()[0], logSuccess);
            }

            /// <summary>
            /// 获取嵌入dll里的ab包 (调用方dll) (仅有一个嵌入的资源时)
            /// </summary>
            /// <param name="logSuccess">显示成功消息</param>
            /// <returns>ab包</returns>
            /// <exception cref="ArgumentException"><paramref name="assembly"/> 拥有超过1个嵌入的资源时抛出</exception>
            public static UnityEngine.AssetBundle GetAssetBundle(bool logSuccess = false) =>
                GetAssetBundle(Assembly.GetCallingAssembly(), logSuccess);
        }
    }
}
