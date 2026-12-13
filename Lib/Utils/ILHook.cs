//using MonoMod.RuntimeDetour;
//using NativeILHook;
//using System;
//using System.Collections.Generic;
//using System.Diagnostics;
//using System.Linq;
//using System.Runtime.InteropServices;
//using System.Text;
//using System.Threading.Tasks;
//using UnityEngine;

//namespace CustomizeLib.BepInEx
//{
//    public static partial class Utils
//    {
//        public static class ILHook
//        {
//            public static string GameAssemblyPath => Path.Combine(Environment.CurrentDirectory, "GameAssembly.dll").Replace('/', Path.DirectorySeparatorChar);
//            public static string MetadataPath => Path.Combine(Application.dataPath, "il2cpp_data", "Metadata", "global-metadata.dat").Replace('/', Path.DirectorySeparatorChar);

//            // Generate by AI

//            /// <summary>
//            /// BepInEx / HarmonyX based <see cref="IIlHookDetourBackend"/>.
//            ///
//            /// For each inline-hook site the engine hands you a <c>callbackId</c>. You register the managed
//            /// replacement for that site with <see cref="RegisterCallback"/> (usually right after building the
//            /// plan, before calling <see cref="HookPlan.Apply(IIlHookDetourBackend, IntPtr)"/>). The replacement
//            /// delegate's signature MUST match the native IL2CPP method being hooked - this is exactly the same
//            /// constraint BepInEx/HarmonyX impose on a normal native detour.
//            /// </summary>
//            public sealed class BepInExBackend : IIlHookDetourBackend, IDisposable
//            {
//                private readonly object _gate = new();
//                private readonly Dictionary<string, NativeDetour> _detours = new(StringComparer.Ordinal);
//                private readonly Dictionary<string, Delegate> _callbacks = new(StringComparer.Ordinal);
//                // Keep generated trampoline delegates alive for the detour's lifetime. Marshal.GetFunctionPointerForDelegate
//                // returns a pointer into a native thunk that is only valid while the delegate is rooted.
//                private readonly Dictionary<string, Delegate> _trampolines = new(StringComparer.Ordinal);

//                /// <summary>Optional logger (BepInEx ManualLogSource). Null is fine.</summary>
//                public Action<string>? Log { get; set; }

//                /// <summary>
//                /// Register the managed replacement for a single hook site, identified by its <c>callbackId</c>
//                /// (available from <see cref="HookSite.CallbackId"/> after the plan is built). The delegate must
//                /// match the native method's signature.
//                /// </summary>
//                public void RegisterCallback(string callbackId, Delegate replacement)
//                {
//                    if (string.IsNullOrEmpty(callbackId))
//                        throw new ArgumentException("callbackId is required", nameof(callbackId));
//                    ArgumentNullException.ThrowIfNull(replacement);
//                    lock (_gate)
//                        _callbacks[callbackId] = replacement;
//                }

//                /// <summary>
//                /// Retrieve the generated trampoline (call-original delegate) for a hook site, if one was minted
//                /// during <see cref="Hook"/>. Returns false when no trampoline is available - either the site was
//                /// never hooked, or your MonoMod build's <c>GenerateTrampoline&lt;T&gt;()</c> is unavailable.
//                /// Cast the returned <see cref="Delegate"/> to your native method's delegate type to invoke the
//                /// original implementation from inside your managed replacement.
//                /// </summary>
//                public bool TryGetTrampoline(string callbackId, out Delegate? trampoline)
//                {
//                    lock (_gate)
//                        return _trampolines.TryGetValue(callbackId ?? "", out trampoline);
//                }

//                /// <summary>
//                /// Register one replacement used for ANY site that has no site-specific callback. Convenient when
//                /// you hook a single method and want one managed body for all of its inline-hook sites.
//                /// </summary>
//                public Delegate? DefaultCallback { get; set; }

//                // ---- IIlHookDetourBackend --------------------------------------------------

//                /// <summary>
//                /// Install an inline detour at <paramref name="address"/>. Looks up the registered managed
//                /// replacement for <paramref name="callbackId"/> (or <see cref="DefaultCallback"/>) and redirects
//                /// the native method there. Returns the trampoline (original function pointer) so the
//                /// replacement can call the original; returns <see cref="IntPtr.Zero"/> if no replacement is
//                /// registered for this site.
//                /// </summary>
//                public IntPtr Hook(IntPtr address, string callbackId, byte[] originalBytes)
//                {
//                    Delegate? replacement;
//                    lock (_gate)
//                        _callbacks.TryGetValue(callbackId ?? "", out replacement);

//                    replacement ??= DefaultCallback;

//                    if (replacement == null)
//                    {
//                        Log?.Invoke($"[NativeILHook/BepInEx] no replacement registered for site '{callbackId}' " +
//                                    $"at 0x{address.ToInt64():X}; skipping (site will be ineffective).");
//                        return IntPtr.Zero;
//                    }

//                    // MonoMod.RuntimeDetour.NativeDetour installs the detour on construction. We marshal the
//                    // managed replacement to a native function pointer and use the universal (IntPtr, IntPtr)
//                    // constructor - this is the most widely available NativeDetour ctor across MonoMod builds.
//                    // The `replacement` delegate is rooted in _callbacks (or via DefaultCallback), so the native
//                    // thunk produced by GetFunctionPointerForDelegate stays valid for the detour's lifetime.
//                    var replacementPtr = Marshal.GetFunctionPointerForDelegate(replacement);
//                    var detour = new NativeDetour(address, replacementPtr);
//                    lock (_gate)
//                        _detours[callbackId ?? address.ToString("X")] = detour;

//                    // Obtain the original entry point (trampoline) so the managed replacement COULD call the
//                    // original. NativeDetour in BepInEx 6 / HarmonyX-bundled MonoMod has NO `Trampoline`
//                    // property - the supported API is GenerateTrampoline<T>(). We use the replacement's own
//                    // delegate type as the signature (it already matches the native IL2CPP method's calling
//                    // convention), so the trampoline is a correctly-shaped bridge to the original native code.
//                    //
//                    // The engine only uses this return value as a success flag (origin != IntPtr.Zero); it does
//                    // not forward the trampoline into the replacement. We still return the real trampoline when
//                    // we can, because some hosts read HookSite/backend state to call the original manually.
//                    try
//                    {
//                        // Resolve the parameterless generic overload GenerateTrampoline<T>() (returns a delegate
//                        // of type T). We avoid GetMethod(name, Type.EmptyTypes) to dodge any AmbiguousMatchException
//                        // if a MonoMod build also ships a GenerateTrampoline(MethodBase) overload.
//                        System.Reflection.MethodInfo? genDef = null;
//                        foreach (var m in typeof(NativeDetour).GetMethods())
//                        {
//                            if (m.Name == "GenerateTrampoline" && m.IsGenericMethodDefinition &&
//                                m.GetParameters().Length == 0)
//                            {
//                                genDef = m;
//                                break;
//                            }
//                        }
//                        if (genDef == null)
//                            throw new MissingMethodException("MonoMod.RuntimeDetour.NativeDetour.GenerateTrampoline<T>() not found");

//                        var gen = genDef.MakeGenericMethod(replacement.GetType());
//                        // GenerateTrampoline<T>() always returns a live delegate; the cast-from-object? only trips
//                        // nullable analysis, so assert non-null with the null-forgiving operator.
//                        var trampoline = (Delegate?)gen.Invoke(detour, null)!;

//                        lock (_gate)
//                            _trampolines[callbackId ?? address.ToString("X")] = trampoline;

//                        return Marshal.GetFunctionPointerForDelegate(trampoline);
//                    }
//                    catch (System.Exception ex)
//                    {
//                        // Defensive: the detour IS installed; we just couldn't mint the call-original handle.
//                        // Return the target address as a non-zero "installed" sentinel. NOTE: in this fallback
//                        // case the returned pointer must NOT be used as a call-original (it would recurse into
//                        // the detour). The engine only reads it as a boolean, so the site is still reported as
//                        // successfully hooked.
//                        Log?.Invoke($"[NativeILHook/BepInEx] GenerateTrampoline failed ({ex.Message}); " +
//                                    "detour is installed but the call-original handle is unavailable. " +
//                                    "Returning a non-zero sentinel so the site is still marked applied.");
//                        return address;
//                    }
//                }

//                /// <summary>
//                /// Apply a plain in-memory byte patch (used for byte-patch sites: NOP of a single whole native
//                /// instruction). Mirrors what BepInEx/MonoMod do to flip memory protection before writing.
//                /// </summary>
//                public void WriteBytes(IntPtr address, byte[] patch, byte[] original)
//                {
//                    if (patch == null || original == null || patch.Length != original.Length)
//                        throw new ArgumentException("patch and original must be the same non-zero length");

//                    var old = MemoryPatcher.ChangeProtection(address, patch.Length, MemoryPatcher.PAGE_EXECUTE_READWRITE);
//                    try
//                    {
//                        Marshal.Copy(patch, 0, address, patch.Length);
//                    }
//                    finally
//                    {
//                        MemoryPatcher.ChangeProtection(address, patch.Length, old);
//                        // On x86/x64 the written bytes are live code; drop them from the instruction cache so the
//                        // CPU does not execute stale cached instructions.
//                        MemoryPatcher.FlushInstructionCache(address, patch.Length);
//                    }
//                }

//                // ---- lifecycle ------------------------------------------------------------

//                /// <summary>Undo every installed detour (restore the originals).</summary>
//                public void UndoAll()
//                {
//                    lock (_gate)
//                    {
//                        foreach (var d in _detours.Values)
//                        {
//                            try { d.Undo(); } catch { /* best effort */ }
//                            try { d.Dispose(); } catch { /* best effort */ }
//                        }
//                        _detours.Clear();
//                        _trampolines.Clear();
//                    }
//                }

//                public void Dispose() => UndoAll();

//                /// <summary>
//                /// Tiny P/Invoke wrapper around the page-protection + cache-flush primitives BepInEx/MonoMod use when
//                /// they patch executable memory. Kept local so the backend has zero dependency beyond the runtime.
//                /// </summary>
//                internal static class MemoryPatcher
//                {
//                    public const uint PAGE_EXECUTE_READWRITE = 0x40;
//                    public const uint PAGE_EXECUTE_READ = 0x20;

//                    [DllImport("kernel32.dll", SetLastError = true)]
//                    private static extern bool VirtualProtect(IntPtr lpAddress, UIntPtr dwSize, uint flNewProtect, out uint lpflOldProtect);

//                    [DllImport("kernel32.dll", SetLastError = true)]
//                    private static extern bool FlushInstructionCache(IntPtr hProcess, IntPtr lpBaseAddress, UIntPtr dwSize);

//                    public static uint ChangeProtection(IntPtr address, int size, uint newProtect)
//                    {
//                        if (!VirtualProtect(address, (UIntPtr)size, newProtect, out var old))
//                            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(),
//                                "VirtualProtect failed while changing memory protection for a hook patch");
//                        return old;
//                    }

//                    public static void FlushInstructionCache(IntPtr address, int size)
//                    {
//                        // -1 (IntPtr) as hProcess means the current process.
//                        FlushInstructionCache(new IntPtr(-1), address, (UIntPtr)size);
//                    }
//                }
//            }
//        }
//    }
//}
