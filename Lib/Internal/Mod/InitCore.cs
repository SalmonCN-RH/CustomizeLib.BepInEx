using BepInEx;
using BepInEx.Unity.IL2CPP;
using Mono.Cecil;
using System.Reflection;

namespace CustomizeLib.BepInEx.Internal.Mod
{
    [BepInPriority(BepInPriority.Low)]
    [BepInPlugin(ModInfo.PreInit_GUID, ModInfo.PreInit_NAME, ModInfo.PreInit_VER)]
    internal class InitCore : BasePlugin
    {
        public override void Load()
        {
            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (dir != null)
            {
                // 遍历所有 .dll 和 .exe
                foreach (var file in Directory.EnumerateFiles(dir, "*.dll", SearchOption.AllDirectories))
                    TryLoadDll(file);
                foreach (var file in Directory.EnumerateFiles(dir, "*.exe", SearchOption.AllDirectories))
                    TryLoadDll(file);
            }

            var methods = Utils.Type.GetAllMethods(
                types: Utils.Type.GetAllDerivedTypes<IInitTask>(Utils.Type.GetAllAssemblies()),
                filter: (t) => Utils.Type.TryGetMethodWithFlag(t, "RunAll", Utils.Type.DefaultDeclaredOnly));
            foreach (var method in methods)
            {
                try
                {
                    method.Invoke(null, []);
                }
                catch (Exception ex)
                {
                    Log.LogError(
                        $"Error in execute {nameof(IInitTask)}: \n" +
                        $"Message: {ex.Message}\n" +
                        $"{ex.StackTrace}\n" +
                        $"ToString: \n" +
                        $"{ex}");
                }
            }

            IModTask.RunAllCallback<IInitTask>([]);
        }

        private static void TryLoadDll(string path)
        {
            try
            {
                var asmName = AssemblyName.GetAssemblyName(path);

                foreach (var asm in Utils.Type.GetAllAssemblies())
                    if (AssemblyName.ReferenceMatchesDefinition(asm.GetName(), asmName))
                        return;

                using var assembly = AssemblyDefinition.ReadAssembly(path, new()
                {
                    ReadSymbols = false,
                    ReadingMode = ReadingMode.Deferred,
                    InMemory = true
                });

                if (assembly.CustomAttributes.Any(attr => attr.AttributeType.FullName == typeof(CuLibLoad).FullName))
                    Assembly.LoadFrom(path);
            }
            catch (BadImageFormatException) { }
            catch (FileLoadException) { }
            catch (Exception ex)
            {
                Logger.LogError(
                    $"Load failed: {path}: \n" +
                    $"Message: {ex.Message}\n" +
                    $"{ex.StackTrace}\n" +
                    $"ToString: \n" +
                    $"{ex}");
            }
        }
    }
}
