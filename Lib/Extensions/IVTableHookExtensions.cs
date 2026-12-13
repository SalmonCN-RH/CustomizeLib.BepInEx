using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public static partial class Extensions
    {
        /// <summary>
        /// 获取 <paramref name="hook"/> 的 Originals
        /// </summary>
        /// <typeparam name="TDelegate">委托类型</typeparam>
        /// <param name="hook"><see cref="IVTableHook{TDelegate}"/> 实例</param>
        /// <returns>实例的 Originals</returns>
        public static TDelegate[] GetOriginals<TDelegate>(this IVTableHook<TDelegate> hook) where TDelegate : Delegate =>
            hook.Originals;

        /// <summary>
        /// 获取 <paramref name="hook"/> 当前调用帧的 CallingIdx
        /// </summary>
        /// <typeparam name="TDelegate">委托类型</typeparam>
        /// <param name="hook"><see cref="IVTableHook{TDelegate}"/> 实例</param>
        /// <returns>实例当前调用帧的 CallingIdx</returns>
        /// <exception cref="InvalidOperationException">当前不处于该 Hook 的调用中</exception>
        public static uint GetCallingIdx<TDelegate>(this IVTableHook<TDelegate> hook) where TDelegate : Delegate =>
            IVTableHook<TDelegate>.GetCurrentIdx(hook);

        /// <summary>
        /// 调用 <paramref name="hook"/> 当前 Hook 的原函数
        /// </summary>
        /// <typeparam name="TDelegate">委托类型</typeparam>
        /// <param name="hook"><see cref="IVTableHook{TDelegate}"/> 实例</param>
        /// <param name="param">调用参数</param>
        /// <returns>原函数的返回值</returns>
        /// <exception cref="InvalidOperationException">当前不处于该 Hook 的调用中, 或 Hook 尚未应用</exception>
        public static object? CallCurrent<TDelegate>(this IVTableHook<TDelegate> hook, object[] param) where TDelegate : Delegate
        {
            // 先查帧 (不存在会抛出明确异常), 再取原函数; 顺序颠倒会把原有的 NRE/空索引错误掩盖掉
            var idx = hook.GetCallingIdx();
            var originals = hook.GetOriginals() ?? throw new InvalidOperationException("Hook 尚未应用, Originals 为 null");
            return originals[idx].DynamicInvoke(param);
        }

    }
}
