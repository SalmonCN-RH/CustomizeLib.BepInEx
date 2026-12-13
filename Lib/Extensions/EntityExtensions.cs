namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        public static IDamageable IDamageable(this Entity entity) =>
            entity.Cast<IDamageable>();
        public static IDamageMaker IDamageMaker(this Entity entity) =>
            entity.Cast<IDamageMaker>();
    }
}
