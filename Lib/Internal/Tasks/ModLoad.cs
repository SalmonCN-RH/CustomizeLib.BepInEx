namespace CustomizeLib.BepInEx.Internal.Tasks
{
    /// <summary>
    /// Lib初始化
    /// </summary>
    internal struct ModLoad : ILoadTask
    {
        // 优先做初始化
        public readonly int GetOrder() => CuLibPriority.Early;

        public readonly void OnLoad()
        {
            // 初始化控制台
            Utils.Console.SetOutputEncoding();
            
            Register();
        }

        private static void Register()
        {
            Utils.Type.GetAllDerivedTypes<IRegister>(Utils.Type.GetAllAssemblies(), false).Select(t => (IRegister)Activator.CreateInstance(t)!).
                OrderBy(reg => reg.GetOrder()).DoAll(r => r.Register());
        }
    }
}
