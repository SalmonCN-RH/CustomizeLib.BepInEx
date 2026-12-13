using BepInEx;
using BepInEx.Unity.IL2CPP;
using System.Reflection;

namespace CustomizeLib.BepInEx.Internal.Mod
{
    [BepInPlugin(ModInfo.Core_GUID, ModInfo.Core_NAME, ModInfo.Core_VER)]
    [BepInPriority(BepInPriority.High)]
    internal class ModCore : BasePlugin
    {
        internal static ModCore Instance { get; private set; } = null!;

        public override void Load()
        {
            Instance = this;

            var dlls = Utils.Type.GetAllAssemblies();

            var methods = Utils.Type.GetAllMethods(
                types: [.. Utils.Type.GetAllDerivedTypes<ILoadTask>(Utils.Type.GetAllAssemblies()).Where(t => !t.IsGenericType), 
                        .. Utils.Type.GetAllDerivedTypes<IGenericTask>(Utils.Type.GetAllAssemblies()).Where(t => !t.IsGenericType)],
                filter: (t) => Utils.Type.TryGetMethodWithFlag(t, "RunAll", Utils.Type.DefaultDeclaredOnly));
            foreach (var method in methods)
            {
                try
                {
                    method.Invoke(null, []);
                }
                catch (Exception ex)
                {
                    LibLogger.LogError(
                        $"Error in execute ILoadTask or IGenericTask: \n" +
                        Utils.Exception.FormatException(ex));
                }
            }

            IModTask.RunAllCallback<ILoadTask>([]);
        }
    }
}
