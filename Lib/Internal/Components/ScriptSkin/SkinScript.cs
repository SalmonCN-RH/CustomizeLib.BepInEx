using CustomizeLib.BepInEx.Internal.Tasks.ModReg;
using CustomizeLib.BepInEx.Internal.Behaviours;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal static class SkinScript
    {
        private static bool Inited { get; set; } = false;
        private sealed record FileSkinScript(
            CustomPlantSkinFromFile Data,
            AssetBundle? Bundle,
            CustomPlantSkinData SkinData);

        private static Dictionary<(PlantType PlantType, int SkinIndex), FileSkinScript> FileSkinScripts { get; } = [];
        private static JsonSerializerOptions ScriptJsonOptions { get; } = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        internal static void Init()
        {
            if (Inited) return;

            Inited = true;
            InstructionMgr.RegisterBuiltIns();

            try
            {
                var scriptPath = GetScriptPath();
                if (!Directory.Exists(scriptPath)) Directory.CreateDirectory(scriptPath);

                foreach (var path in Directory.GetFiles(scriptPath, "*.json", SearchOption.AllDirectories))
                {
                    try
                    {
                        var config = File.ReadAllText(path);
                        if (string.IsNullOrWhiteSpace(config)) continue;

                        var instruction = JsonSerializer.Deserialize<CustomInstruction>(config, ScriptJsonOptions);
                        if (instruction == null)
                        {
                            Logger.LogWarning($"Can't parse the custom instruction file ({path})");
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(instruction.Name))
                            instruction.Name = Path.GetFileNameWithoutExtension(path);
                        if (string.IsNullOrWhiteSpace(instruction.Name))
                        {
                            Logger.LogWarning($"Can't determine the name of the custom instruction ({path})");
                            continue;
                        }

                        instruction.Calls ??= [];
                        instruction.Parameters ??= [];
                        InstructionMgr.Load(instruction);
                    }
                    catch (Exception e)
                    {
                        Logger.LogError(
                            $"An exception occurred while loading the custom instruction ({path}):\n" +
                            $"{Utils.Exception.FormatException(e)}");
                    }
                }
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"An exception occurred while loading custom instructions:\n" +
                    $"{Utils.Exception.FormatException(e)}");
            }
        }

        internal static void Execute(CustomPlantSkinFromFile data, AssetBundle? bundle = null, CustomPlantSkinData? skinData = null)
        {
            if (data.Instructions == null || data.Instructions.Count == 0) return;

            var ctx = new InstructionContext
            {
                Skin = data,
                SkinData = skinData,
                Bundle = bundle,
                Prefab = skinData?.Prefab,
                Preview = skinData?.Preview
            };

            ExecuteInstructionList(ctx, data.Instructions, $"skin {data.Id}");
        }

        internal static void ExecuteInstructionList(InstructionContext ctx,
            IReadOnlyList<CustomPlantSkinFromFile.InstructionData> instructions, string owner)
        {
            if (instructions == null || instructions.Count == 0) return;

            foreach (var instructionData in instructions)
            {
                if (string.IsNullOrWhiteSpace(instructionData.Instruction))
                {
                    Logger.LogWarning($"Empty instruction name in {owner}");
                    continue;
                }

                try
                {
                    JsonElement? args = instructionData.Args is { } argsValue
                        ? argsValue.Clone()
                        : null;

                    if (!InstructionMgr.TryCreate(instructionData.Instruction, args, out var runner))
                    {
                        Logger.LogWarning(
                            $"Can't find an instruction named {instructionData.Instruction} in the currently defined instructions");
                        continue;
                    }

                    var task = runner.Execute(ctx);
                    task?.GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception e)
                {
                    Logger.LogError(
                        $"An exception occurred while executing instruction {instructionData.Instruction} for {owner}:\n" +
                        $"{Utils.Exception.FormatException(e)}");
                }
            }
        }

        internal static void AttachLifecycle(CustomPlantSkinFromFile data, AssetBundle? bundle, CustomPlantSkinData skinData)
        {
            try
            {
                var registration = SkinLifecycleRegistry.Register(data, bundle, skinData);
                if (registration == null) return;

                var prefab = skinData.Prefab;
                if (prefab == null) return;

                var behaviour = prefab.GetComponent<SkinLifecycleBehaviour>();
                if (behaviour == null) behaviour = prefab.AddComponent<SkinLifecycleBehaviour>();
                behaviour.Handle = registration.Handle;
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"Failed to attach lifecycle behaviour for skin {data.Id}:\n" +
                    $"{Utils.Exception.FormatException(e)}");
            }
        }

        internal static void RegisterFileSkin(PlantType plantType, int skinIndex,
            CustomPlantSkinFromFile data, AssetBundle? bundle, CustomPlantSkinData skinData)
        {
            FileSkinScripts[(plantType, skinIndex)] = new(data, bundle, skinData);
        }

        internal static void ExecuteSkinSwitch(PlantType plantType, int skinIndex, bool entering,
            int oldIndex = -1, int newIndex = -1)
        {
            if (!FileSkinScripts.TryGetValue((plantType, skinIndex), out var script)) return;
            if (script.Data.SkinSwitchInstructions == null || script.Data.SkinSwitchInstructions.Count == 0)
                return;

            var key = entering ? "enter" : "exit";
            var instructions = script.Data.SkinSwitchInstructions
                .FirstOrDefault(pair => string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
            if (instructions == null || instructions.Count == 0)
            {
                var alternateKey = entering ? "on_enter" : "on_exit";
                instructions = script.Data.SkinSwitchInstructions
                    .FirstOrDefault(pair => string.Equals(pair.Key, alternateKey, StringComparison.OrdinalIgnoreCase)).Value;
            }
            if (instructions == null || instructions.Count == 0)
            {
                var legacyKey = entering ? "onenter" : "onexit";
                instructions = script.Data.SkinSwitchInstructions
                    .FirstOrDefault(pair => string.Equals(pair.Key, legacyKey, StringComparison.OrdinalIgnoreCase)).Value;
            }

            if (instructions == null || instructions.Count == 0) return;

            var ctx = new InstructionContext
            {
                Skin = script.Data,
                SkinData = script.SkinData,
                Bundle = script.Bundle,
                Prefab = script.SkinData.Prefab,
                Preview = script.SkinData.Preview
            };
            ctx.States["skin_switch"] = new Dictionary<string, object?>
            {
                ["entering"] = entering,
                ["plant_type"] = (int)plantType,
                ["skin_index"] = skinIndex,
                ["old_index"] = oldIndex,
                ["new_index"] = newIndex
            };

            ExecuteInstructionList(ctx, instructions,
                $"skin {script.Data.Id} switch {(entering ? "enter" : "exit")}");
        }

        private static string GetScriptPath() => Path.Combine(
            Directory.GetParent(Application.dataPath)!.FullName,
            "BepInEx", "plugins", "Skin", "Script");
    }

    internal static class InstructionMgr
    {
        private static Dictionary<string, Func<JsonElement, IInstruction>> Factories { get; set; } = [];

        internal static void RegisterBuiltIns()
        {
            foreach (var type in Utils.Type.GetAllDerivedTypes<IInstruction>(typeof(InstructionMgr).Assembly, false))
            {
                var attr = type.GetCustomAttribute<BuiltInInstructionAttribute>();
                if (attr == null) continue;

                if (string.IsNullOrWhiteSpace(attr.Name))
                {
                    Logger.LogWarning($"Built-in instruction {type.FullName} has an empty name");
                    continue;
                }

                var method = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Create" &&
                        m.GetParameters() is [{ ParameterType: var paramType }] &&
                        paramType == typeof(JsonElement));
                if (method == null || !typeof(IInstruction).IsAssignableFrom(method.ReturnType))
                {
                    Logger.LogWarning(
                        $"Built-in instruction {type.FullName} must declare static IInstruction Create(JsonElement args)");
                    continue;
                }

                RegisterBuiltIn(attr.Name, args => (IInstruction)method.Invoke(null, [args])!);
            }
        }

        internal static void RegisterBuiltIn<T>(string type, Func<JsonElement, T> factory) where T : IInstruction
            => Register(type, factory);

        internal static void Register<T>(string type, Func<JsonElement, T> factory) where T : IInstruction
        {
            if (string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("Instruction type cannot be empty", nameof(type));
            ArgumentNullException.ThrowIfNull(factory);

            Factories[type] = args => factory(args);
        }

        internal static bool TryCreate(string type, JsonElement? args, out IInstruction ins)
        {
            if (Factories.TryGetValue(type, out var f))
            {
                ins = f(args ?? default);
                return true;
            }
            ins = null!;
            return false;
        }

        internal static void Load(CustomInstruction ins)
        {
            if (ins == null) throw new ArgumentNullException(nameof(ins));
            if (string.IsNullOrWhiteSpace(ins.Name))
                throw new ArgumentException("The custom instruction name cannot be empty", nameof(ins));

            var calls = ins.Calls?
                .Select(call => new InstructionCall
                {
                    Target = call.Target ?? "",
                    Args = call.Args?.Clone()
                })
                .ToList() ?? [];
            var parameters = ins.Parameters?
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList() ?? [];

            if (Factories.ContainsKey(ins.Name))
                Logger.LogWarning($"The custom instruction named {ins.Name} overrides an existing instruction");

            Register(ins.Name, args => new CompositeInstruction(
                calls,
                args.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? null : args.Clone(),
                ins.Name,
                parameters));
        }
    }
}
