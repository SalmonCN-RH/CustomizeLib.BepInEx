using CustomizeLib.BepInEx.Internal.Behaviours;
using CustomizeLib.BepInEx.Internal.Tasks.ModReg;
using System.Text.Json;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal enum SkinLifecycleTrigger
    {
        Awake,
        OnEnable,
        Start,
        Update,
        LateUpdate,
        FixedUpdate,
        OnDisable,
        OnDestroy
    }

    internal sealed class SkinLifecycleRegistration
    {
        internal int Handle { get; init; }
        internal CustomPlantSkinFromFile Skin { get; init; }
        internal AssetBundle? Bundle { get; init; }
        internal CustomPlantSkinData? SkinData { get; init; }
        internal Dictionary<SkinLifecycleTrigger, List<CustomPlantSkinFromFile.InstructionData>> Triggers { get; init; } = [];
    }

    internal static class SkinLifecycleRegistry
    {
        private static readonly object Gate = new();
        private static readonly Dictionary<int, SkinLifecycleRegistration> Registrations = [];
        private static int NextHandle;

        internal static SkinLifecycleRegistration? Register(CustomPlantSkinFromFile data, AssetBundle? bundle,
            CustomPlantSkinData skinData)
        {
            if (data.LifecycleInstructions == null || data.LifecycleInstructions.Count == 0) return null;

            var triggers = new Dictionary<SkinLifecycleTrigger, List<CustomPlantSkinFromFile.InstructionData>>();
            foreach (var pair in data.LifecycleInstructions)
            {
                var name = pair.Key?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    Logger.LogWarning($"Skin {data.Id} has an empty lifecycle trigger name");
                    continue;
                }

                if (!TryParseTrigger(name, out var trigger))
                {
                    Logger.LogWarning(
                        $"Skin {data.Id} has an unknown lifecycle trigger '{name}'. " +
                        "Supported: awake, on_enable, start, update, late_update, fixed_update, on_disable, on_destroy");
                    continue;
                }

                if (pair.Value == null || pair.Value.Count == 0) continue;

                if (!triggers.TryGetValue(trigger, out var list))
                    triggers[trigger] = list = [];
                list.AddRange(pair.Value);
            }

            if (triggers.Count == 0) return null;

            var registration = new SkinLifecycleRegistration
            {
                Handle = Interlocked.Increment(ref NextHandle),
                Skin = data,
                Bundle = bundle,
                SkinData = skinData,
                Triggers = triggers
            };

            lock (Gate)
                Registrations[registration.Handle] = registration;

            return registration;
        }

        internal static bool TryGet(int handle, out SkinLifecycleRegistration? registration)
        {
            lock (Gate)
                return Registrations.TryGetValue(handle, out registration);
        }

        private static bool TryParseTrigger(string name, out SkinLifecycleTrigger trigger)
        {
            switch (name.Trim().ToLowerInvariant())
            {
                case "awake":
                    trigger = SkinLifecycleTrigger.Awake;
                    return true;
                case "onenable":
                case "on_enable":
                    trigger = SkinLifecycleTrigger.OnEnable;
                    return true;
                case "start":
                    trigger = SkinLifecycleTrigger.Start;
                    return true;
                case "update":
                    trigger = SkinLifecycleTrigger.Update;
                    return true;
                case "lateupdate":
                case "late_update":
                    trigger = SkinLifecycleTrigger.LateUpdate;
                    return true;
                case "fixedupdate":
                case "fixed_update":
                    trigger = SkinLifecycleTrigger.FixedUpdate;
                    return true;
                case "ondisable":
                case "on_disable":
                    trigger = SkinLifecycleTrigger.OnDisable;
                    return true;
                case "ondestroy":
                case "on_destroy":
                    trigger = SkinLifecycleTrigger.OnDestroy;
                    return true;
                default:
                    trigger = default;
                    return false;
            }
        }
    }

    internal static class SkinLifecycleRunner
    {
        private sealed class InstanceState
        {
            internal InstructionContext Context = null!;
            internal bool Running;
        }

        private static readonly object Gate = new();
        private static readonly Dictionary<int, InstanceState> InstanceStates = [];

        internal static void Run(SkinLifecycleBehaviour behaviour, SkinLifecycleTrigger trigger)
        {
            if (behaviour == null) return;

            int handle;
            try
            {
                handle = behaviour.Handle;
            }
            catch
            {
                return;
            }

            if (handle <= 0) return;
            if (!SkinLifecycleRegistry.TryGet(handle, out var registration) || registration == null) return;

            GameObject? prefab;
            int instanceId;
            try
            {
                prefab = behaviour.gameObject;
                instanceId = behaviour.GetInstanceID();
            }
            catch
            {
                return;
            }

            if (prefab == null)
            {
                if (trigger == SkinLifecycleTrigger.OnDestroy)
                    RunDestroy(instanceId, registration, trigger, null);
                return;
            }

            if (trigger == SkinLifecycleTrigger.OnDestroy)
            {
                RunDestroy(instanceId, registration, trigger, prefab);
                return;
            }

            try
            {
                // 只对场景中的实例执行，避免对 AssetBundle 中的 Prefab 资产本身执行。
                if (!prefab.scene.IsValid()) return;
            }
            catch
            {
                return;
            }

            InstanceState state;
            lock (Gate)
            {
                if (!InstanceStates.TryGetValue(instanceId, out state!))
                {
                    state = new InstanceState
                    {
                        Context = new InstructionContext
                        {
                            Skin = registration.Skin,
                            SkinData = registration.SkinData,
                            Bundle = registration.Bundle,
                            Prefab = prefab,
                            Preview = registration.SkinData?.Preview
                        }
                    };
                    InstanceStates[instanceId] = state;
                }

                if (state.Running) return;
                state.Running = true;
                state.Context.Prefab = prefab;
            }

            if (!registration.Triggers.TryGetValue(trigger, out var instructions) ||
                instructions == null || instructions.Count == 0)
            {
                lock (Gate)
                    state.Running = false;
                return;
            }

            try
            {
                state.Context.ResetExecutionBudget();
                SkinScript.ExecuteInstructionList(state.Context, instructions,
                    $"skin {registration.Skin.Id} lifecycle {trigger}");
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"An exception occurred while executing lifecycle {trigger} for skin {registration.Skin.Id}:\n" +
                    $"{Utils.Exception.FormatException(e)}");
            }
            finally
            {
                lock (Gate)
                {
                    state.Running = false;
                    if (trigger == SkinLifecycleTrigger.OnDestroy)
                        InstanceStates.Remove(instanceId);
                }
            }
        }

        private static void RunDestroy(int instanceId, SkinLifecycleRegistration registration,
            SkinLifecycleTrigger trigger, GameObject? prefab)
        {
            InstanceState? state;
            lock (Gate)
            {
                if (!InstanceStates.TryGetValue(instanceId, out state))
                {
                    state = new InstanceState
                    {
                        Context = new InstructionContext
                        {
                            Skin = registration.Skin,
                            SkinData = registration.SkinData,
                            Bundle = registration.Bundle,
                            Prefab = prefab,
                            Preview = registration.SkinData?.Preview
                        }
                    };
                    InstanceStates[instanceId] = state;
                }
                if (state.Running)
                {
                    return;
                }
                state.Running = true;
            }

            if (!registration.Triggers.TryGetValue(trigger, out var instructions) ||
                instructions == null || instructions.Count == 0)
            {
                lock (Gate)
                    InstanceStates.Remove(instanceId);
                return;
            }

            try
            {
                state.Context.ResetExecutionBudget();
                SkinScript.ExecuteInstructionList(state.Context, instructions,
                    $"skin {registration.Skin.Id} lifecycle {trigger}");
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"An exception occurred while executing lifecycle {trigger} for skin {registration.Skin.Id}:\n" +
                    $"{Utils.Exception.FormatException(e)}");
            }
            finally
            {
                lock (Gate)
                    InstanceStates.Remove(instanceId);
            }
        }
    }
}
