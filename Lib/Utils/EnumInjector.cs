using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class EnumInjector
        {
            public static Dictionary<string, object> PrepareDic(Dictionary<string, int> dic) =>
                dic.ToDictionary(kvp => kvp.Key, kvp => (object)PrepareValue(kvp.Value));

            // Thanks to LibraHp
            public static int PrepareValue(int value)
            {
                uint encoded = unchecked((uint)((value << 1) ^ (value >> 31)));
                if (encoded < 0x80)
                    return (int)encoded;

                if (encoded < 0x4000)
                    return (int)((encoded >> 8) | 0x80 | ((encoded & 0xFF) << 8));

                // The injector allocates four bytes for an Int32 enum, so the five-byte form cannot fit.
                if (encoded >= 0x20000000)
                    throw new ArgumentOutOfRangeException(nameof(value), value, "The travel enum constant must fit in four bytes.");

                return unchecked((int)((encoded >> 24) | 0xC0 |
                    ((encoded >> 8) & 0xFF00) | ((encoded & 0xFF00) << 8) | ((encoded & 0xFF) << 24)));
            }
        }
    }
}
