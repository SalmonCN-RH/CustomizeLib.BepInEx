using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        public static bool IsObjExist(this GameObject go) => 
            !(go == null || go.IsDestroyed());
    }
}
