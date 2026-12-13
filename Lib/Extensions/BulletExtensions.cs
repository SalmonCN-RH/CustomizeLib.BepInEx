namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        public static IDamageMaker IDamageMaker(this Bullet entity) =>
            entity.Cast<IDamageMaker>();
    }
}
