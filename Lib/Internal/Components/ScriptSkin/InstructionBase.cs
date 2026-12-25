using CustomizeLib.BepInEx.Internal.Tasks.ModReg;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal interface IInstruction
    {
        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default);
    }

    internal sealed class InstructionContext
    {
        internal const int MaxInstructionDepth = 64;
        internal const int MaxInstructionSteps = 10000;
        internal const int MaxLoopIterations = 1000;

        internal Dictionary<string, object> States { get; } = [];
        internal CustomPlantSkinFromFile? Skin { get; set; }
        internal CustomPlantSkinData? SkinData { get; set; }
        internal AssetBundle? Bundle { get; set; }
        internal GameObject? Prefab { get; set; }
        internal GameObject? Preview { get; set; }
        internal int Depth { get; private set; }
        internal int Steps { get; private set; }

        internal void ResetExecutionBudget()
        {
            Depth = 0;
            Steps = 0;
        }

        internal void EnterInstruction()
        {
            if (Depth >= MaxInstructionDepth)
                throw new InvalidOperationException($"Exceeded the maximum instruction nesting depth of {MaxInstructionDepth}");

            Steps++;
            if (Steps > MaxInstructionSteps)
                throw new InvalidOperationException($"Exceeded the maximum instruction execution count of {MaxInstructionSteps}");

            Depth++;
        }

        internal void ExitInstruction()
        {
            if (Depth > 0) Depth--;
        }
    }

    public sealed class CustomInstruction
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        [JsonPropertyName("parameters")]
        public List<string> Parameters { get; set; } = [];
        [JsonPropertyName("calls")]
        public List<InstructionCall> Calls { get; set; } = [];
    }

    public sealed class InstructionCall
    {
        [JsonPropertyName("target")]
        public string Target { get; set; } = "";
        [JsonPropertyName("args")]
        public JsonElement? Args { get; set; }
    }

    /// <summary>
    /// Mark an <see cref="IInstruction"/> implementation as a built-in instruction.
    /// The marked type must provide a static <c>Create(JsonElement)</c> method returning an <see cref="IInstruction"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    internal sealed class BuiltInInstructionAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }
}
