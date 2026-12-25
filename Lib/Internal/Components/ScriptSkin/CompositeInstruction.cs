using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal sealed class CompositeInstruction : IInstruction
    {
        private List<InstructionCall> Calls { get; }
        private JsonElement? Args { get; }
        private List<string> Parameters { get; }
        private string Name { get; }
        private List<IInstruction> Cache { get; } = [];
        private bool Inited { get; set; } = false;

        internal CompositeInstruction(IEnumerable<InstructionCall> calls, JsonElement? args = null, string name = "",
            IEnumerable<string>? parameters = null)
        {
            Calls = calls?.ToList() ?? [];
            Args = args;
            Parameters = parameters?.ToList() ?? [];
            Name = name;
        }

        internal CompositeInstruction(IEnumerable<(string name, JsonElement element)> instructions)
            : this(instructions.Select(instruction => new InstructionCall
            {
                Target = instruction.name,
                Args = instruction.element
            }))
        {
        }

        private void Prepare()
        {
            if (Inited) return;
            Inited = true;

            foreach (var call in Calls)
            {
                if (string.IsNullOrWhiteSpace(call.Target))
                {
                    Logger.LogWarning($"Empty instruction target in composite instruction {Name}");
                    continue;
                }

                try
                {
                    var args = InstructionArgs.Resolve(call.Args, Args, Parameters);
                    if (InstructionMgr.TryCreate(call.Target, args, out var ins))
                        Cache.Add(ins);
                    else
                        Logger.LogWarning($"Can't find an instruction named {call.Target} in the currently defined instructions");
                }
                catch (Exception e)
                {
                    Logger.LogError(
                        $"An exception occurred while preparing instruction {call.Target} in composite instruction {Name}:\n" +
                        $"{Utils.Exception.FormatException(e)}");
                }
            }
        }

        public async Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            Prepare();

            foreach (var instruction in Cache)
            {
                cancellation.ThrowIfCancellationRequested();
                ctx.EnterInstruction();
                try
                {
                    await instruction.Execute(ctx, cancellation);
                }
                finally
                {
                    ctx.ExitInstruction();
                }
            }
        }
    }
}
