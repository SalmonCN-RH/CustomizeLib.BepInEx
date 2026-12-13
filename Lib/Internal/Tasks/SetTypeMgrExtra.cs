using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Tasks
{
    internal struct SetTypeMgrExtra : ILoadTask
    {
        public readonly void OnLoad()
        {
            foreach (var (pt, tags) in Variables.PlantDatas.Value)
                foreach (var tag in tags)
                    ProcessItem(pt, tag);

            foreach (var (zt, datas) in Variables.ZombieDatas.Value)
                foreach (var data in datas)
                    ProcessItem(zt, data);
        }

        private static void ProcessItem<T>(T item, string tag)
        {
            TryAddItemTo(item, typeof(TypeData), tag);
            TryAddItemTo(item, typeof(TypeMgr), tag);
        }

        private static void TryAddItemTo<T>(T item, Type type, string tag)
        {
            var prop = type.GetProperty(tag, Utils.Type.DefaultFlag);
            if (prop != null && prop.CanRead && prop.CanWrite)
            {
                var obj = prop.GetValue(null);
                if (obj is Il2CppSystem.Collections.Generic.HashSet<T> set)
                {
                    set.Add(item);
                    prop.SetValue(null, set); // 写回
                }
            }
        }
    }
}
