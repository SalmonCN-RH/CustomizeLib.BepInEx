using BepInEx.Unity.IL2CPP.Utils.Collections;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        /// <summary>
        /// 对 <paramref name="enumerable"/> 里的所有元素执行 <paramref name="action"/> 操作
        /// </summary>
        /// <typeparam name="T">类型</typeparam>
        /// <param name="enumerable">集合</param>
        /// <param name="action">操作</param>
        /// <returns>原集合</returns>
        public static IEnumerable<T> DoAll<T>(this IEnumerable<T> enumerable, Action<T> action)
        {
            foreach (var item in enumerable) action.Invoke(item);
            return enumerable;
        }

        /// <summary>
        /// 获取 <paramref name="collection"/> 中的随机元素
        /// </summary>
        /// <typeparam name="T">集合类型</typeparam>
        /// <param name="collection">集合</param>
        /// <returns>元素</returns>
        /// <exception cref="ArgumentNullException">当 <paramref name="collection"/> 为 null 时抛出</exception>
        /// <exception cref="InvalidOperationException">当 <paramref name="collection"/> 没有元素时抛出</exception>
        public static T GetRandomItem<T>(this IEnumerable<T> collection)
        {
            ArgumentNullException.ThrowIfNull(collection, nameof(collection));

            // 对 List 的 O(1) 特判
            if (collection is IList<T> list)
            {
                if (list.Count == 0) throw new InvalidOperationException($"The {collection} is empty");
                return list[UnityEngine.Random.Range(0, list.Count)];
            }

            if (collection is IReadOnlyList<T> roList)
            {
                if (roList.Count == 0) throw new InvalidOperationException($"The {collection} is empty");
                return roList[UnityEngine.Random.Range(0, roList.Count)];
            }

            // 通用的水库采样
            using var enumerator = collection.GetEnumerator();
            if (!enumerator.MoveNext())  // 初始在第 1 个元素前
                throw new InvalidOperationException($"The {collection} is empty");

            T result = enumerator.Current;   // 第 1 个元素
            int count = 1;

            // 水库采样
            while (enumerator.MoveNext())
            {
                count++;
                if (UnityEngine.Random.Range(0, count) == 0)
                    result = enumerator.Current;
            }
            return result;
        }

        public static Il2CppSystem.Collections.IEnumerable Il2Cpp(this IEnumerable enumerator) =>
            enumerator.WrapToIl2Cpp();
        public static IEnumerable Managed(this Il2CppSystem.Collections.IEnumerable enumerator) =>
            enumerator.WrapToManaged();
    }
}
