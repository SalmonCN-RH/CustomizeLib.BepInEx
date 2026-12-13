using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Runtime;
using Il2CppInterop.Runtime.Runtime.VersionSpecific.Class;
using Il2CppInterop.Runtime.Runtime.VersionSpecific.MethodInfo;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx
{
    public interface IVTableHook
    {
        /// <summary>
        /// 动态创建 <see cref="IVTableHook{TDelegate}"/>
        /// </summary>
        /// <typeparam name="TDelegate">委托类型</typeparam>
        /// <param name="targets">目标地址</param>
        /// <param name="utils">Hook 的工具方法的代理</param>
        /// <param name="function">Hook 函数</param>
        /// <returns><see cref="IVTableHook{TDelegate}"/> 对象</returns>
        public static IVTableHook<TDelegate> Create<TDelegate>(VTableHookTarget[] targets, out VTableHookUtils<TDelegate> utils, TDelegate function) where TDelegate : Delegate
        {
            var res = new DynamicVTableHook<TDelegate>(targets, function);
            utils = new(res);
            return res;
        }

        /// <summary>
        /// 动态创建并应用 <see cref="IVTableHook{TDelegate}"/>
        /// </summary>
        /// <typeparam name="TDelegate">委托类型</typeparam>
        /// <param name="targets">目标地址</param>
        /// <param name="utils">Hook 的工具方法的代理</param>
        /// <param name="function">Hook 函数</param>
        /// <returns><see cref="IVTableHook{TDelegate}"/> 对象</returns>
        public static IVTableHook<TDelegate> CreateAndApply<TDelegate>(VTableHookTarget[] targets, out VTableHookUtils<TDelegate> utils, TDelegate function) where TDelegate : Delegate
        {
            var result = (DynamicVTableHook<TDelegate>)Create(targets, out utils, function);
            result.Apply(out _);
            return result;
        }
    }

    public unsafe partial interface IVTableHook<TDelegate>
    {
        /// <summary>
        /// 让生成的委托与 MethodInfo 拷贝不要被 GC 回收
        /// </summary>
        private static List<(TDelegate original, TDelegate hook, IntPtr wrapMethod, INativeMethodInfoStruct methodCopy)> GCKeepAlive { get; set; } = [];

        /// <summary>
        /// 每个线程独占的调用帧栈, 记录当前正在执行的 Hook 调用, 替代实例字段 CallingIdx, 保证并发与重入安全
        /// </summary>
        private static ThreadLocal<Stack<(IVTableHook<TDelegate> hook, uint idx)>> Frames { get; } = new(() => []);

        GameAppEvent IGameAppEvent.Filter => GameAppEvent.PostAwake;

        /// <summary>
        /// 在 OnEvent 时自动触发启用 Hook
        /// </summary>
        void IGameAppEvent.OnEvent() => ApplyHook();

        /// <summary>
        /// 应用 Hook
        /// </summary>
        public void ApplyHook()
        {
            if (CachedDatas.ContainsKey(this)) return; // 已经应用过了就不要再应用了

            var targets = GetHookTargets();
            var originals = new TDelegate[targets.Length];

            CachedData = new()
            {
                Originals = originals,
            };

            for (uint i = 0; i < targets.Length; ++i)
            {
                var target = targets[i];

                var vtable = (VirtualInvokeData*)target.VTablePointer;
                var invokeData = vtable[target.Slot];

                // 备份 original
                var original = Marshal.GetDelegateForFunctionPointer<TDelegate>(invokeData.methodPtr);
                originals[i] = original;

                var originalMethodPtr = invokeData.method;

                var copy = UnityVersionHandler.NewMethod(); // 创建一个新的结构体
                var size = UnityVersionHandler.MethodSize();
                Buffer.MemoryCopy(invokeData.method, copy.MethodInfoPointer, size, size); // 复制原来的数据
                var (wrapperPtr, wrapper) = Wrap(i, target.ClassPointer); // 获取包装后的函数指针
                copy.MethodPointer = copy.VirtualMethodPointer = wrapperPtr;
                var copyPtr = copy.MethodInfoPointer;

                GCKeepAlive.Add((original, wrapper, wrapperPtr, copy));

                // 把新的 VirtualInvokeData 写回去
                invokeData.methodPtr = wrapperPtr;
                invokeData.method = copyPtr;
                vtable[target.Slot] = invokeData;

                // 影响 runtime_invoke
                if (target.ClassPointer != IntPtr.Zero) // IntPtr.Zero 不处理
                {
                    var classStruct = UnityVersionHandler.Wrap((Il2CppClass*)target.ClassPointer);
                    var methods = classStruct.Methods;
                    for (var j = 0; j < classStruct.MethodCount; j++)
                    {
                        if (methods[j] == originalMethodPtr)
                        {
                            methods[j] = copyPtr;
                            break;
                        }
                    }
                }
            }

            OnApplyHook();
        }

        /// <summary>
        /// 进入 Hook 调用, 压入当前调用帧 (由 wrapper 生成的 IL 在 try 块开头调用)
        /// </summary>
        /// <param name="hook">正在执行的 Hook 实例</param>
        /// <param name="idx">当前调用的目标槽位索引</param>
        internal static void EnterCall(IVTableHook<TDelegate> hook, uint idx) => Frames.Value!.Push((hook, idx));

        /// <summary>
        /// 退出 Hook 调用, 弹出当前调用帧 (由 wrapper 生成的 IL 在 finally 块中调用, 异常路径也能弹出)
        /// </summary>
        /// <param name="hook">正在执行的 Hook 实例</param>
        internal static void LeaveCall(IVTableHook<TDelegate> hook)
        {
            // finally 是严格 LIFO 的, 只有栈顶属于自己的时候才弹出
            if (Frames.Value is { Count: > 0 } stack && EqualityComparer<IVTableHook<TDelegate>>.Default.Equals(stack.Peek().hook, hook))
                stack.Pop();
        }

        /// <summary>
        /// 获取指定 Hook 实例当前调用的槽位索引
        /// </summary>
        /// <param name="hook">查询的 Hook 实例</param>
        /// <returns>从栈顶向下查找到的第一个属于 <paramref name="hook"/> 的调用帧的槽位索引 (即最内层重入帧)</returns>
        /// <exception cref="InvalidOperationException">当前不处于 <paramref name="hook"/> 的 Hook 调用中</exception>
        internal static uint GetCurrentIdx(IVTableHook<TDelegate> hook)
        {
            // Stack<T> 的枚举顺序是 LIFO (栈顶在前), 因此第一个匹配项就是最内层帧
            if (Frames.IsValueCreated)
            {
                foreach (var (frameHook, idx) in Frames.Value!)
                {
                    if (EqualityComparer<IVTableHook<TDelegate>>.Default.Equals(frameHook, hook))
                        return idx;
                }
            }
            throw new InvalidOperationException("Currently not in the call frame of this Hook (called outside the Hook function / called late / not yet applied), can't determine the slot index");
        }

        /// <summary>
        /// 判断 wrapper 是否应进入 Hook: 仅当调用实例的运行时类型恰好为目标类时进入,
        /// 子类实例即使继承了被 hook 的 vtable 槽也直接调用原函数
        /// </summary>
        /// <param name="obj">TDelegate 的第一个参数 (Il2CppObject 指针)</param>
        /// <param name="targetClass">目标类指针, <see cref="IntPtr.Zero"/> 表示不检查</param>
        internal static bool EnterHook(IntPtr obj, IntPtr targetClass)
            => targetClass == IntPtr.Zero || IL2CPP.il2cpp_object_get_class(obj) == targetClass;

        /// <summary>
        /// 创建包装器函数
        /// </summary>
        /// <param name="idx">设置的 idx</param>
        /// <param name="targetClass">目标类指针, 用于类型检查</param>
        /// <returns>(包装后的托管函数指针, 包装后的托管函数委托)</returns>
        /// <exception cref="ArgumentException"></exception>
        internal (IntPtr wrapperPtr, TDelegate wrapper) Wrap(uint idx, IntPtr targetClass)
        {
            var invoke = typeof(TDelegate).GetMethod("Invoke", Utils.Type.DefaultFlag) ?? throw new ArgumentException($"Can't find the Invoke method in TDelegate");
            var parameters = invoke.GetParameters();
            var returnType = invoke.ReturnType;

            // 复制参数
            var paramTypes = new Type[parameters.Length + 1];
            paramTypes[0] = typeof(IVTableHook<TDelegate>);
            for (int i = 0; i < parameters.Length; ++i)
                paramTypes[i + 1] = parameters[i].ParameterType;

            var dm = new DynamicMethod(
                name: $"DynamicWrapper_{typeof(TDelegate).Name}_{idx}",
                returnType: returnType,
                parameterTypes: paramTypes,
                owner: GetType(), // 不能使用接口类作为 owner 参数
                skipVisibility: true);

            // if (!IVTableHook<TDelegate>.EnterHook(arg1, targetClass)) return this.Originals[idx].Invoke(arg1, ...);
            // try {
            //     IVTableHook<TDelegate>.EnterCall(this, idx);
            //     ret = this.GetHookFunction().Invoke(arg0, arg1, ...);
            // } finally {
            //     IVTableHook<TDelegate>.LeaveCall(this);   // 用户函数抛异常时也保证弹出
            // }
            // return ret;

            var shouldHook = typeof(IVTableHook<TDelegate>).GetMethod(nameof(EnterHook), Utils.Type.DefaultFlag) ??
                throw new ArgumentException($"Can't find the {nameof(EnterHook)} method");
            var enterCall = typeof(IVTableHook<TDelegate>).GetMethod(nameof(EnterCall), Utils.Type.DefaultFlag) ??
                throw new ArgumentException($"Can't find the {nameof(EnterCall)} method");
            var leaveCall = typeof(IVTableHook<TDelegate>).GetMethod(nameof(LeaveCall), Utils.Type.DefaultFlag) ??
                throw new ArgumentException($"Can't find the {nameof(LeaveCall)} method");
            var getHookFunction = typeof(IVTableHook<TDelegate>).GetMethod(nameof(GetHookFunction), Utils.Type.DefaultFlag)!;
            var getOriginals = typeof(IVTableHook<TDelegate>).GetProperty(nameof(Originals))!.GetMethod!;

            var il = dm.GetILGenerator();
            LocalBuilder? retVal = returnType != typeof(void) ? il.DeclareLocal(returnType) : null;
            var bypass = il.DefineLabel();

            // if (!IVTableHook<TDelegate>.EnterHook(arg1, targetClass)) goto bypass;
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Ldc_I8, (long)targetClass);
            il.Emit(OpCodes.Conv_I);
            il.Emit(OpCodes.Call, shouldHook);
            il.Emit(OpCodes.Brfalse, bypass);

            il.BeginExceptionBlock(); // try

            // EnterCall(this, idx)
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4, unchecked((int)idx));
            il.Emit(OpCodes.Call, enterCall);

            // this.GetHookFunction().Invoke(arg0, arg1, arg2, ...)
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, getHookFunction);
            for (int i = 0; i < parameters.Length; ++i)
                il.Emit(OpCodes.Ldarg, i + 1);
            il.Emit(OpCodes.Callvirt, invoke);
            if (retVal != null)
                il.Emit(OpCodes.Stloc, retVal);

            il.BeginFinallyBlock(); // finally
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, leaveCall);
            il.EndExceptionBlock();

            if (retVal != null)
                il.Emit(OpCodes.Ldloc, retVal);
            il.Emit(OpCodes.Ret);

            il.MarkLabel(bypass);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Callvirt, getOriginals);
            il.Emit(OpCodes.Ldc_I4, unchecked((int)idx));
            il.Emit(OpCodes.Ldelem_Ref);
            for (int i = 0; i < parameters.Length; ++i)
                il.Emit(OpCodes.Ldarg, i + 1);
            il.Emit(OpCodes.Callvirt, invoke);
            il.Emit(OpCodes.Ret);

            var d = dm.CreateDelegate<TDelegate>(this);
            return (Marshal.GetFunctionPointerForDelegate(d), d);
        }

    }

    public struct VTableHookData<TDelegate> where TDelegate : Delegate
    {
        public TDelegate[] Originals { get; set; }
    }

    public unsafe struct VTableHookTarget(IntPtr vTablePointer, ushort slot, IntPtr classPointer)
    {
        internal IntPtr VTablePointer { get; set; } = vTablePointer;
        internal ushort Slot { get; set; } = slot;
        /// <summary>
        /// 目标类的 <see cref="Il2CppClass"/>* 指针, <see cref="IntPtr.Zero"/> 表示所有未重写子类均触发 Hook
        /// </summary>
        internal IntPtr ClassPointer { get; set; } = classPointer;

        public VTableHookTarget(VirtualInvokeData* vtable, ushort slot) : this((IntPtr)vtable, slot, IntPtr.Zero) { }
        public VTableHookTarget(INativeClassStruct classStruct, ushort slot) : this(classStruct.VTable, slot, (IntPtr)classStruct.ClassPointer) { }
        public VTableHookTarget(Il2CppClass* clazz, ushort slot) : this(UnityVersionHandler.Wrap(clazz), slot) { }
        public VTableHookTarget(Type type, ushort slot) : this((Il2CppClass*)Il2CppClassPointerStore.GetNativeClassPointer(type), slot) { }
        public VTableHookTarget(string asmNameWithDll, string namespaze, string name, ushort slot) : this((Il2CppClass*)IL2CPP.GetIl2CppClass(asmNameWithDll, namespaze, name), slot) { }
        public VTableHookTarget(Il2CppSystem.Type type, ushort slot) : this($"{type.Assembly.GetName().Name}.dll", type.Namespace ?? "", type.Name, slot) { }
    }

    internal class DynamicVTableHook<TDelegate>(VTableHookTarget[] targets, TDelegate function) : IVTableHook<TDelegate> where TDelegate : Delegate
    {
        private TDelegate Function { get; set; } = function;
        private VTableHookTarget[] HookTargets { get; set; } = targets;

        public TDelegate GetHookFunction() => Function;
        public VTableHookTarget[] GetHookTargets() => HookTargets;

        public void Apply(out TDelegate[] originals)
        {
            ((IVTableHook<TDelegate>)this).ApplyHook(); // 先应用
            originals = this.GetOriginals(); // 然后才能拿到 originals
        }
    }

    public struct VTableHookUtils<TDelegate>(IVTableHook<TDelegate> hook) where TDelegate : Delegate
    {
        private IVTableHook<TDelegate> Hook { get; set; } = hook;

        public readonly uint CallingIdx => Hook.GetCallingIdx();
        public readonly TDelegate[] Originals => Hook.GetOriginals();
        public readonly object? CallCurrent(object[] param) => Hook.CallCurrent(param);
    }
}
