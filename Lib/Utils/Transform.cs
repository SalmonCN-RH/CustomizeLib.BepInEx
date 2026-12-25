using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class Transform
        {
            public static UnityEngine.Transform FindChild(UnityEngine.Transform transform, string name)
            {
                for (int i = 0; i < transform.childCount; ++i)
                {
                    var child = transform.GetChild(i);
                    if (child.name == name) return child;
                    var result = FindChild(child, name);
                    if (result != null) return result;
                }
                return null!;
            }
        }
    }
}
