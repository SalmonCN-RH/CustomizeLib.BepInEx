using System.Collections;
using System.Reflection;
using System.Text.Json;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    /// <summary>
    /// Get a value from the current context, skin prefab, plant, GameAPP or resources and store it in state.
    /// Args: { "key": "state_key", "source": "context|prefab|preview|plant|bundle|game_app|resources_manager|resources", "path": "a.b", "default": ... } or [key, path, source?].
    /// </summary>
    [BuiltInInstruction("builtin:get")]
    internal sealed class GetInstruction : IInstruction
    {
        private string Key { get; }
        private string Source { get; }
        private string Path { get; }
        private JsonElement? DefaultValue { get; }

        private GetInstruction(string key, string source, string path, JsonElement? defaultValue)
        {
            Key = key;
            Source = source;
            Path = path;
            DefaultValue = defaultValue;
        }

        internal static IInstruction Create(JsonElement args)
        {
            if (args.ValueKind == JsonValueKind.Array)
            {
                var arrayKey = args.GetArrayLength() > 0 && args[0].ValueKind == JsonValueKind.String
                    ? args[0].GetString()
                    : null;
                var arrayPath = args.GetArrayLength() > 1 && args[1].ValueKind == JsonValueKind.String
                    ? args[1].GetString()
                    : "";
                var arraySource = args.GetArrayLength() > 2 && args[2].ValueKind == JsonValueKind.String
                    ? (args[2].GetString() ?? "context").Trim()
                    : "context";
                if (string.IsNullOrWhiteSpace(arrayKey) || !InstructionRuntime.IsKnownSource(arraySource))
                {
                    Logger.LogWarning("Instruction builtin:get array form requires [key, path, optional source]");
                    return NoOpInstruction.Instance;
                }
                return new GetInstruction(arrayKey!, arraySource, arrayPath ?? "", null);
            }

            if (args.ValueKind != JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:get expects a JSON object with key/source/path");
                return NoOpInstruction.Instance;
            }

            if (!InstructionRuntime.TryGetProperty(args, "key", out var keyElement) ||
                keyElement.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(keyElement.GetString()))
            {
                Logger.LogWarning("Instruction builtin:get requires a non-empty string 'key'");
                return NoOpInstruction.Instance;
            }

            var source = "context";
            if (InstructionRuntime.TryGetProperty(args, "source", out var sourceElement))
            {
                if (sourceElement.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(sourceElement.GetString()))
                {
                    Logger.LogWarning("Instruction builtin:get 'source' must be a non-empty string");
                    return NoOpInstruction.Instance;
                }
                source = sourceElement.GetString()!.Trim();
            }

            if (!InstructionRuntime.IsKnownSource(source))
            {
                Logger.LogWarning($"Instruction builtin:get has an unknown source '{source}'; source names are case-sensitive and must be lowercase");
                return NoOpInstruction.Instance;
            }

            var path = "";
            if (InstructionRuntime.TryGetProperty(args, "path", out var pathElement))
            {
                if (pathElement.ValueKind != JsonValueKind.String)
                {
                    Logger.LogWarning("Instruction builtin:get 'path' must be a string");
                    return NoOpInstruction.Instance;
                }
                path = pathElement.GetString() ?? "";
            }

            JsonElement? defaultValue = null;
            if (InstructionRuntime.TryGetProperty(args, "default", out var defaultElement))
                defaultValue = defaultElement.Clone();

            return new GetInstruction(keyElement.GetString()!, source, path, defaultValue);
        }

        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            InstructionRuntime.TryResolveSourcePath(ctx, Source, Path, out var value, out var found);

            if (found)
            {
                ctx.States[Key] = value ?? (object)InstructionRuntime.NullJsonElement;
            }
            else if (DefaultValue is { } defaultValue)
            {
                ctx.States[Key] = defaultValue.Clone();
            }
            else
            {
                Logger.LogWarning($"Instruction builtin:get couldn't find {Source} path '{Path}' for state key '{Key}'");
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Store a value in instruction state, or set a property/field on the skin prefab/preview/plant.
    /// Args:
    ///   Context state: { "key": "contextKey", "value": ... } or [key, value]
    ///   Member: { "path": "Plant.shoot", "value": ... }
    ///           { "path": "Prefab.@Plant.shoot", "value": ... }
    ///           { "target": "Plant", "property": "shoot", "value": ... }
    ///           { "target": "Prefab.@Plant", "property": "shoot", "value": ... }
    /// Value supports refs like { "child": "Body/Shoot" }, { "plant": "shoot" },
    /// { "prefab": "..." }, { "preview": "..." }, { "context": "..." }, { "resources": "..." }, { "game_app": "..." }.
    /// </summary>
    [BuiltInInstruction("builtin:set")]
    internal sealed class SetInstruction : IInstruction
    {
        private bool IsStateKeyMode { get; }
        private string Key { get; }
        private string Path { get; }
        private JsonElement? Value { get; }

        private SetInstruction(bool isStateKeyMode, string key, string path, JsonElement? value)
        {
            IsStateKeyMode = isStateKeyMode;
            Key = key;
            Path = path;
            Value = value;
        }

        internal static IInstruction Create(JsonElement args)
        {
            string? key = null;
            string? path = null;
            JsonElement? value = null;

            switch (args.ValueKind)
            {
                case JsonValueKind.Array:
                    if (args.GetArrayLength() > 0 && args[0].ValueKind == JsonValueKind.String)
                        key = args[0].GetString();
                    if (args.GetArrayLength() > 1)
                        value = args[1].Clone();
                    break;
                case JsonValueKind.Object:
                    if (InstructionRuntime.TryGetProperty(args, "value", out var valueElement))
                        value = valueElement.Clone();

                    string? pathProperty = null;
                    if (InstructionRuntime.TryGetProperty(args, "path", out var pathElement) &&
                        pathElement.ValueKind == JsonValueKind.String)
                        pathProperty = pathElement.GetString();

                    string? target = null;
                    if (InstructionRuntime.TryGetProperty(args, "target", out var targetElement) &&
                        targetElement.ValueKind == JsonValueKind.String)
                        target = targetElement.GetString();

                    string? member = null;
                    if (InstructionRuntime.TryGetProperty(args, "property", out var propertyElement) &&
                        propertyElement.ValueKind == JsonValueKind.String)
                        member = propertyElement.GetString();
                    else if (InstructionRuntime.TryGetProperty(args, "field", out var fieldElement) &&
                        fieldElement.ValueKind == JsonValueKind.String)
                        member = fieldElement.GetString();
                    else if (InstructionRuntime.TryGetProperty(args, "member", out var memberElement) &&
                        memberElement.ValueKind == JsonValueKind.String)
                        member = memberElement.GetString();

                    if (!string.IsNullOrWhiteSpace(pathProperty))
                        path = !string.IsNullOrWhiteSpace(target) ? $"{target}.{pathProperty}" : pathProperty;
                    else if (!string.IsNullOrWhiteSpace(target))
                        path = !string.IsNullOrWhiteSpace(member) ? $"{target}.{member}" : target;
                    else if (InstructionRuntime.TryGetProperty(args, "key", out var keyElement) &&
                        keyElement.ValueKind == JsonValueKind.String)
                        key = keyElement.GetString();
                    break;
            }

            if (!string.IsNullOrWhiteSpace(path))
                return new SetInstruction(false, "", path!, value);

            if (!string.IsNullOrWhiteSpace(key))
                return new SetInstruction(true, key!, "", value);

            if (args.ValueKind == JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:set requires a 'key' or a 'path'/'target'");
                return NoOpInstruction.Instance;
            }

            Logger.LogWarning("Instruction builtin:set requires a non-empty string 'key'");
            return NoOpInstruction.Instance;
        }

        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            object? resolved;
            if (Value is not { } template)
            {
                resolved = IsStateKeyMode ? InstructionRuntime.NullJsonElement : null;
            }
            else if (!InstructionRuntime.TryResolveValue(template, ctx, out resolved, out var found) || !found)
            {
                Logger.LogWarning(IsStateKeyMode
                    ? $"Instruction builtin:set couldn't resolve the value for state key '{Key}'"
                    : $"Instruction builtin:set couldn't resolve the value for path '{Path}'");
                return Task.CompletedTask;
            }

            if (IsStateKeyMode)
            {
                ctx.States[Key] = resolved ?? (object)InstructionRuntime.NullJsonElement;
                return Task.CompletedTask;
            }

            if (!InstructionRuntime.TrySetPath(ctx, Path, resolved, out var error))
                Logger.LogWarning($"Instruction builtin:set failed to set '{Path}': {error}");

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Invoke a host-registered capability.
    /// Args: { "name": "capabilityName", "args": ... } or "capabilityName" or [name, args].
    /// </summary>
    [BuiltInInstruction("builtin:call")]
    internal sealed class CallInstruction : IInstruction
    {
        private string Name { get; }
        private JsonElement Arguments { get; }

        private CallInstruction(string name, JsonElement arguments)
        {
            Name = name;
            Arguments = arguments;
        }

        internal static IInstruction Create(JsonElement args)
        {
            string? name = null;
            var arguments = InstructionRuntime.NullJsonElement;

            switch (args.ValueKind)
            {
                case JsonValueKind.String:
                    name = args.GetString();
                    break;
                case JsonValueKind.Array:
                    if (args.GetArrayLength() > 0 && args[0].ValueKind == JsonValueKind.String)
                        name = args[0].GetString();
                    if (args.GetArrayLength() > 1)
                        arguments = args[1].Clone();
                    break;
                case JsonValueKind.Object:
                    if (InstructionRuntime.TryGetProperty(args, "name", out var nameElement) ||
                        InstructionRuntime.TryGetProperty(args, "capability", out nameElement))
                    {
                        if (nameElement.ValueKind == JsonValueKind.String)
                            name = nameElement.GetString();
                    }
                    if (InstructionRuntime.TryGetProperty(args, "args", out var argsElement))
                        arguments = argsElement.Clone();
                    break;
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                Logger.LogWarning("Instruction builtin:call requires a capability name");
                return NoOpInstruction.Instance;
            }

            return new CallInstruction(name!, arguments);
        }

        public async Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            if (!InstructionCapabilities.TryGet(Name, out var capability))
            {
                Logger.LogWarning($"Can't find an instruction capability named {Name}");
                return;
            }

            try
            {
                await capability(ctx, Arguments, cancellation);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"An exception occurred while executing instruction capability {Name}:\n" +
                    $"{Utils.Exception.FormatException(e)}");
            }
        }
    }

    /// <summary>
    /// Copy components (and optionally their public property/field data) from a source GameObject
    /// to the skin Prefab or another GameObject, adding missing component types.
    /// Args:
    /// {
    ///   "from": { "resources": "Path/To/Prefab" } / { "context": "src" } / { "resources_manager": "plantPrefabs.X" } / "path",
    ///   "to": "prefab" (default) / "preview" / "prefab.Child" / { "context": "..." },
    ///   "types": ["SpecialComponent"],
    ///   "exclude": ["SomeComponent"],
    ///   "copy_data": true,
    ///   "copy_references": false
    /// }
    /// </summary>
    [BuiltInInstruction("builtin:copy_components")]
    internal sealed class CopyComponentsInstruction : IInstruction
    {
        private static HashSet<string> SkipMembers { get; } = new(StringComparer.OrdinalIgnoreCase)
        {
            "gameObject", "transform", "name", "tag", "hideFlags"
        };

        private JsonElement Source { get; }
        private JsonElement? TargetValue { get; }
        private string? TargetPath { get; }
        private List<string> IncludeTypes { get; }
        private List<string> ExcludeTypes { get; }
        private bool CopyData { get; }
        private bool CopyReferences { get; }

        private CopyComponentsInstruction(JsonElement source, JsonElement? targetValue, string? targetPath,
            List<string> includeTypes, List<string> excludeTypes, bool copyData, bool copyReferences)
        {
            Source = source;
            TargetValue = targetValue;
            TargetPath = targetPath;
            IncludeTypes = includeTypes;
            ExcludeTypes = excludeTypes;
            CopyData = copyData;
            CopyReferences = copyReferences;
        }

        internal static IInstruction Create(JsonElement args)
        {
            if (args.ValueKind != JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:copy_components expects a JSON object with 'from'");
                return NoOpInstruction.Instance;
            }

            if (!InstructionRuntime.TryGetProperty(args, "from", out var fromElement))
            {
                Logger.LogWarning("Instruction builtin:copy_components requires 'from'");
                return NoOpInstruction.Instance;
            }

            JsonElement? targetValue = null;
            string? targetPath = "prefab";
            if (InstructionRuntime.TryGetProperty(args, "to", out var toElement))
            {
                if (toElement.ValueKind == JsonValueKind.String)
                {
                    var text = toElement.GetString();
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        Logger.LogWarning("Instruction builtin:copy_components 'to' cannot be empty");
                        return NoOpInstruction.Instance;
                    }
                    targetPath = text.Trim();
                }
                else if (toElement.ValueKind == JsonValueKind.Object)
                {
                    targetPath = null;
                    targetValue = toElement.Clone();
                }
                else
                {
                    Logger.LogWarning("Instruction builtin:copy_components 'to' must be a path string or reference object");
                    return NoOpInstruction.Instance;
                }
            }

            var includeTypes = ReadTypeList(args, "types");
            var excludeTypes = ReadTypeList(args, "exclude");

            var copyData = true;
            if (InstructionRuntime.TryGetProperty(args, "copy_data", out var copyDataElement) &&
                !TryParseBool(copyDataElement, out copyData))
            {
                Logger.LogWarning("Instruction builtin:copy_components 'copy_data' must be a boolean");
                return NoOpInstruction.Instance;
            }

            var copyReferences = false;
            if (InstructionRuntime.TryGetProperty(args, "copy_references", out var copyReferencesElement) &&
                !TryParseBool(copyReferencesElement, out copyReferences))
            {
                Logger.LogWarning("Instruction builtin:copy_components 'copy_references' must be a boolean");
                return NoOpInstruction.Instance;
            }

            return new CopyComponentsInstruction(fromElement.Clone(), targetValue, targetPath,
                includeTypes, excludeTypes, copyData, copyReferences);
        }

        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            object? sourceObject;
            bool sourceFound;
            if (Source.ValueKind == JsonValueKind.String)
            {
                var path = Source.GetString() ?? "";
                InstructionRuntime.TryResolvePath(ctx, path, out sourceObject, out sourceFound);
            }
            else
            {
                InstructionRuntime.TryResolveValue(Source, ctx, out sourceObject, out sourceFound);
            }

            if (!sourceFound || sourceObject == null)
            {
                Logger.LogWarning("Instruction builtin:copy_components couldn't resolve 'from'");
                return Task.CompletedTask;
            }

            var sourceGameObject = InstructionRuntime.ToGameObject(sourceObject);
            if (sourceGameObject == null)
            {
                Logger.LogWarning("Instruction builtin:copy_components 'from' is not a GameObject, Transform or Component");
                return Task.CompletedTask;
            }

            object? targetObject;
            if (TargetValue is { } targetTemplate)
            {
                InstructionRuntime.TryResolveValue(targetTemplate, ctx, out targetObject, out var targetFound);
                if (!targetFound || targetObject == null)
                {
                    Logger.LogWarning("Instruction builtin:copy_components couldn't resolve 'to'");
                    return Task.CompletedTask;
                }
            }
            else
            {
                var targetPath = TargetPath ?? "prefab";
                InstructionRuntime.TryResolvePath(ctx, targetPath, out targetObject, out var targetFound);
                if (!targetFound || targetObject == null)
                {
                    Logger.LogWarning($"Instruction builtin:copy_components couldn't resolve target path '{targetPath}'");
                    return Task.CompletedTask;
                }
            }

            var targetGameObject = InstructionRuntime.ToGameObject(targetObject);
            if (targetGameObject == null)
            {
                Logger.LogWarning("Instruction builtin:copy_components target is not a GameObject, Transform or Component");
                return Task.CompletedTask;
            }

            Component[] components;
            try
            {
                components = sourceGameObject.GetComponents<Component>();
            }
            catch (Exception e)
            {
                Logger.LogWarning($"Instruction builtin:copy_components failed to read source components: {e.Message}");
                return Task.CompletedTask;
            }

            var copied = 0;
            foreach (var component in components)
            {
                if (component == null) continue;

                var normalizedSource = InstructionRuntime.NormalizeObject(component) ?? component;
                var names = InstructionRuntime.GetComponentTypeNames(normalizedSource);

                if (normalizedSource is Transform || string.Equals(names.Name, "Transform", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (IncludeTypes.Count > 0 && !MatchesTypeFilter(names, IncludeTypes)) continue;
                if (ExcludeTypes.Count > 0 && MatchesTypeFilter(names, ExcludeTypes)) continue;

                if (!InstructionRuntime.TryGetOrAddComponent(targetGameObject, normalizedSource,
                    out var targetComponent, out var error) || targetComponent == null)
                {
                    Logger.LogWarning($"Instruction builtin:copy_components failed to add/find component {names.Name}: {error}");
                    continue;
                }

                if (CopyData)
                {
                    var normalizedTarget = InstructionRuntime.NormalizeObject(targetComponent) ?? targetComponent;
                    CopyComponentData(normalizedSource, normalizedTarget, CopyReferences);
                }

                copied++;
            }

            Logger.LogDebug($"Instruction builtin:copy_components copied {copied} component(s)");
            return Task.CompletedTask;
        }

        private static List<string> ReadTypeList(JsonElement args, string propertyName)
        {
            var result = new List<string>();
            if (!InstructionRuntime.TryGetProperty(args, propertyName, out var element))
                return result;

            if (element.ValueKind == JsonValueKind.String)
            {
                if (!string.IsNullOrWhiteSpace(element.GetString()))
                    result.Add(element.GetString()!.Trim());
                return result;
            }

            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String) continue;
                    if (!string.IsNullOrWhiteSpace(item.GetString()))
                        result.Add(item.GetString()!.Trim());
                }
            }

            return result;
        }

        private static bool TryParseBool(JsonElement element, out bool value)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.True:
                    value = true;
                    return true;
                case JsonValueKind.False:
                    value = false;
                    return true;
                case JsonValueKind.String:
                    return bool.TryParse(element.GetString(), out value);
                default:
                    value = false;
                    return false;
            }
        }

        private static bool MatchesTypeFilter((string Name, string FullName) names, List<string> filters)
        {
            foreach (var filter in filters)
            {
                if (string.Equals(filter, names.Name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(filter, names.FullName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsHierarchyReferenceType(Type type) =>
            type == typeof(GameObject) ||
            type == typeof(Transform) ||
            typeof(Component).IsAssignableFrom(type);

        private static void CopyComponentData(object source, object target, bool copyReferences)
        {
            var sourceType = source.GetType();
            var targetType = target.GetType();

            foreach (var sourceProperty in sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (sourceProperty.GetIndexParameters().Length != 0 || !sourceProperty.CanRead) continue;
                if (SkipMembers.Contains(sourceProperty.Name)) continue;
                if (!copyReferences && IsHierarchyReferenceType(sourceProperty.PropertyType)) continue;

                var targetProperty = targetType.GetProperty(sourceProperty.Name,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (targetProperty == null || targetProperty.GetIndexParameters().Length != 0 ||
                    !targetProperty.CanWrite || targetProperty.SetMethod == null)
                    continue;

                object? value;
                try
                {
                    value = sourceProperty.GetValue(source);
                }
                catch (Exception e)
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components failed to read {sourceType.Name}.{sourceProperty.Name}: {e.Message}");
                    continue;
                }

                if (!InstructionRuntime.TryConvertValue(value, targetProperty.PropertyType,
                    out var converted, out var conversionError))
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components skipped {sourceType.Name}.{sourceProperty.Name}: {conversionError}");
                    continue;
                }

                try
                {
                    targetProperty.SetValue(target, converted);
                }
                catch (Exception e)
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components failed to set {targetType.Name}.{targetProperty.Name}: {e.Message}");
                }
            }

            foreach (var sourceField in sourceType.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (sourceField.IsInitOnly || sourceField.IsLiteral) continue;
                if (SkipMembers.Contains(sourceField.Name)) continue;
                if (!copyReferences && IsHierarchyReferenceType(sourceField.FieldType)) continue;

                var targetField = targetType.GetField(sourceField.Name,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (targetField == null || targetField.IsInitOnly || targetField.IsLiteral) continue;

                object? value;
                try
                {
                    value = sourceField.GetValue(source);
                }
                catch (Exception e)
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components failed to read {sourceType.Name}.{sourceField.Name}: {e.Message}");
                    continue;
                }

                if (!InstructionRuntime.TryConvertValue(value, targetField.FieldType,
                    out var converted, out var conversionError))
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components skipped {sourceType.Name}.{sourceField.Name}: {conversionError}");
                    continue;
                }

                try
                {
                    targetField.SetValue(target, converted);
                }
                catch (Exception e)
                {
                    Logger.LogWarning(
                        $"Instruction builtin:copy_components failed to set {targetType.Name}.{targetField.Name}: {e.Message}");
                }
            }
        }
    }

    /// <summary>
    /// Conditional branch.
    /// Args: { "condition": { "left": ..., "op": "eq|ne|gt|ge|lt|le|contains|startsWith|endsWith|exists|truthy|empty", "right": ..., "negate": false }, "then": [...], "else": [...] }
    /// </summary>
    [BuiltInInstruction("builtin:if")]
    internal sealed class IfInstruction : IInstruction
    {
        private JsonElement Condition { get; }
        private List<InstructionCall> Then { get; }
        private List<InstructionCall> Else { get; }

        private IfInstruction(JsonElement condition, List<InstructionCall> then, List<InstructionCall> @else)
        {
            Condition = condition;
            Then = then;
            Else = @else;
        }

        internal static IInstruction Create(JsonElement args)
        {
            if (args.ValueKind != JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:if expects a JSON object with condition/then/else");
                return NoOpInstruction.Instance;
            }

            if (!InstructionRuntime.TryGetProperty(args, "condition", out var condition) ||
                condition.ValueKind != JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:if requires a JSON object 'condition'");
                return NoOpInstruction.Instance;
            }

            var then = InstructionRuntime.TryGetProperty(args, "then", out var thenElement)
                ? InstructionRuntime.ParseCalls(thenElement)
                : [];
            var @else = InstructionRuntime.TryGetProperty(args, "else", out var elseElement)
                ? InstructionRuntime.ParseCalls(elseElement)
                : [];

            return new IfInstruction(condition.Clone(), then, @else);
        }

        public async Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            var calls = Evaluate(ctx, Condition) ? Then : Else;
            if (calls.Count > 0)
                await InstructionRuntime.ExecuteCalls(calls, ctx, cancellation);
        }

        private static bool Evaluate(InstructionContext ctx, JsonElement condition)
        {
            if (condition.ValueKind != JsonValueKind.Object) return false;

            var hasLeft = InstructionRuntime.TryGetProperty(condition, "left", out var leftElement);
            var hasRight = InstructionRuntime.TryGetProperty(condition, "right", out var rightElement);

            var op = hasRight ? "eq" : "truthy";
            if (InstructionRuntime.TryGetProperty(condition, "op", out var opElement))
            {
                if (opElement.ValueKind != JsonValueKind.String)
                {
                    Logger.LogWarning("Instruction builtin:if condition 'op' must be a string");
                    return false;
                }
                op = (opElement.GetString() ?? "").Trim().ToLowerInvariant();
            }

            object? left = null;
            var leftFound = false;
            if (hasLeft)
            {
                InstructionRuntime.TryResolveValue(leftElement, ctx, out left, out var resolvedLeftFound);
                leftFound = resolvedLeftFound;
            }

            object? right = null;
            var rightFound = false;
            if (hasRight)
            {
                InstructionRuntime.TryResolveValue(rightElement, ctx, out right, out var resolvedRightFound);
                rightFound = resolvedRightFound;
            }

            bool result;
            switch (op)
            {
                case "exists":
                    result = leftFound && IsPresent(left);
                    break;
                case "truthy":
                    result = leftFound && InstructionRuntime.IsTruthy(left);
                    break;
                case "empty":
                    result = !leftFound || InstructionRuntime.IsEmpty(left);
                    break;
                case "eq":
                    result = InstructionRuntime.AreEqual(left, leftFound, right, rightFound);
                    break;
                case "ne":
                    result = !InstructionRuntime.AreEqual(left, leftFound, right, rightFound);
                    break;
                case "gt":
                case "ge":
                case "lt":
                case "le":
                {
                    var comparison = InstructionRuntime.Compare(left, leftFound, right, rightFound);
                    result = comparison is { } cmp && op switch
                    {
                        "gt" => cmp > 0,
                        "ge" => cmp >= 0,
                        "lt" => cmp < 0,
                        _ => cmp <= 0
                    };
                    break;
                }
                case "contains":
                    result = InstructionRuntime.Contains(left, leftFound, right, rightFound);
                    break;
                case "startswith":
                    result = leftFound && rightFound &&
                        InstructionRuntime.TryGetString(left, out var leftStarts) &&
                        InstructionRuntime.TryGetString(right, out var rightStarts) &&
                        leftStarts.StartsWith(rightStarts, StringComparison.Ordinal);
                    break;
                case "endswith":
                    result = leftFound && rightFound &&
                        InstructionRuntime.TryGetString(left, out var leftEnds) &&
                        InstructionRuntime.TryGetString(right, out var rightEnds) &&
                        leftEnds.EndsWith(rightEnds, StringComparison.Ordinal);
                    break;
                default:
                    Logger.LogWarning($"Instruction builtin:if has an unknown condition operator '{op}'");
                    return false;
            }

            if (InstructionRuntime.TryGetProperty(condition, "negate", out var negateElement) &&
                negateElement.ValueKind == JsonValueKind.True)
                result = !result;

            return result;
        }

        private static bool IsPresent(object? value) =>
            value != null &&
            !(value is JsonElement element && element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined);
    }

    /// <summary>
    /// Iterate over an array/collection and execute nested calls.
    /// Args: { "source": ..., "item": "item", "index": "i", "body": [...], "max_iterations": 1000 }
    /// </summary>
    [BuiltInInstruction("builtin:for_each")]
    internal sealed class ForEachInstruction : IInstruction
    {
        private JsonElement Source { get; }
        private string ItemKey { get; }
        private string? IndexKey { get; }
        private List<InstructionCall> Body { get; }
        private int MaxIterations { get; }

        private ForEachInstruction(JsonElement source, string itemKey, string? indexKey,
            List<InstructionCall> body, int maxIterations)
        {
            Source = source;
            ItemKey = itemKey;
            IndexKey = indexKey;
            Body = body;
            MaxIterations = maxIterations;
        }

        internal static IInstruction Create(JsonElement args)
        {
            if (args.ValueKind != JsonValueKind.Object)
            {
                Logger.LogWarning("Instruction builtin:for_each expects a JSON object with source/item/body");
                return NoOpInstruction.Instance;
            }

            if (!InstructionRuntime.TryGetProperty(args, "source", out var sourceElement))
            {
                Logger.LogWarning("Instruction builtin:for_each requires a 'source'");
                return NoOpInstruction.Instance;
            }

            var itemKey = "item";
            if (InstructionRuntime.TryGetProperty(args, "item", out var itemElement))
            {
                if (itemElement.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(itemElement.GetString()))
                {
                    Logger.LogWarning("Instruction builtin:for_each 'item' must be a non-empty string");
                    return NoOpInstruction.Instance;
                }
                itemKey = itemElement.GetString()!;
            }

            string? indexKey = null;
            if (InstructionRuntime.TryGetProperty(args, "index", out var indexElement))
            {
                if (indexElement.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(indexElement.GetString()))
                {
                    Logger.LogWarning("Instruction builtin:for_each 'index' must be a non-empty string");
                    return NoOpInstruction.Instance;
                }
                indexKey = indexElement.GetString();
            }

            if (!InstructionRuntime.TryGetProperty(args, "body", out var bodyElement) ||
                bodyElement.ValueKind != JsonValueKind.Array)
            {
                Logger.LogWarning("Instruction builtin:for_each requires a 'body' array");
                return NoOpInstruction.Instance;
            }

            var maxIterations = InstructionContext.MaxLoopIterations;
            if (InstructionRuntime.TryGetProperty(args, "max_iterations", out var maxElement))
            {
                if (maxElement.ValueKind != JsonValueKind.Number || !maxElement.TryGetInt32(out var max))
                {
                    Logger.LogWarning("Instruction builtin:for_each 'max_iterations' must be an integer");
                    return NoOpInstruction.Instance;
                }
                maxIterations = Math.Clamp(max, 1, InstructionContext.MaxLoopIterations);
            }

            return new ForEachInstruction(sourceElement.Clone(), itemKey, indexKey,
                InstructionRuntime.ParseCalls(bodyElement), maxIterations);
        }

        public async Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            if (!InstructionRuntime.TryResolveValue(Source, ctx, out var source, out var found) || !found)
            {
                Logger.LogWarning("Instruction builtin:for_each couldn't resolve the source value");
                return;
            }

            if (source == null) return;

            var previousItemExists = ctx.States.TryGetValue(ItemKey, out var previousItem);
            var previousIndexExists = false;
            object? previousIndex = null;
            if (IndexKey != null)
                previousIndexExists = ctx.States.TryGetValue(IndexKey, out previousIndex);

            var iteration = 0;
            try
            {
                foreach (var item in GetItems(source))
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (iteration >= MaxIterations)
                    {
                        Logger.LogWarning(
                            $"Instruction builtin:for_each reached the maximum iteration count of {MaxIterations}");
                        break;
                    }

                    ctx.States[ItemKey] = item ?? (object)InstructionRuntime.NullJsonElement;
                    if (IndexKey != null)
                        ctx.States[IndexKey] = InstructionRuntime.ToJsonElement(iteration);

                    await InstructionRuntime.ExecuteCalls(Body, ctx, cancellation);
                    iteration++;
                }
            }
            finally
            {
                if (previousItemExists) ctx.States[ItemKey] = previousItem!;
                else ctx.States.Remove(ItemKey);

                if (IndexKey != null)
                {
                    if (previousIndexExists) ctx.States[IndexKey] = previousIndex!;
                    else ctx.States.Remove(IndexKey);
                }
            }
        }

        private static IEnumerable<object?> GetItems(object source)
        {
            switch (source)
            {
                case JsonElement element when element.ValueKind == JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                        yield return item.Clone();
                    yield break;
                case JsonElement element when element.ValueKind == JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                        yield return new Dictionary<string, object?>
                        {
                            ["key"] = property.Name,
                            ["value"] = property.Value.Clone()
                        };
                    yield break;
                case JsonElement:
                    yield break;
                case string:
                    yield break;
                case IDictionary dictionary:
                {
                    var enumerator = dictionary.GetEnumerator();
                    while (enumerator.MoveNext())
                        yield return new Dictionary<string, object?>
                        {
                            ["key"] = enumerator.Key,
                            ["value"] = enumerator.Value
                        };
                    yield break;
                }
                case IEnumerable enumerable:
                    foreach (var item in enumerable)
                        yield return item is JsonElement je ? je.Clone() : item;
                    yield break;
            }

            if (InstructionRuntime.IsDictionaryLike(source))
            {
                foreach (var entry in InstructionRuntime.EnumerateDictionaryEntries(
                    source, InstructionContext.MaxLoopIterations + 1))
                    yield return entry;
                yield break;
            }

            foreach (var item in InstructionRuntime.EnumerateReflectionItems(
                source, InstructionContext.MaxLoopIterations + 1))
                yield return item is JsonElement je ? je.Clone() : item;
        }
    }

    /// <summary>
    /// Log a message.
    /// Args: "message" or { "message": ..., "level": ... } or [message...] or { "level": ..., "args": [message...] }.
    /// </summary>
    [BuiltInInstruction("builtin:log")]
    internal sealed class LogInstruction : IInstruction
    {
        private JsonElement Message { get; }
        private string Level { get; }

        private LogInstruction(JsonElement message, string level)
        {
            Message = message;
            Level = level;
        }

        internal static IInstruction Create(JsonElement args)
        {
            var level = "info";
            if (args.ValueKind == JsonValueKind.Object)
            {
                if (InstructionRuntime.TryGetProperty(args, "level", out var levelElement))
                {
                    if (levelElement.ValueKind != JsonValueKind.String ||
                        string.IsNullOrWhiteSpace(levelElement.GetString()))
                    {
                        Logger.LogWarning("Instruction builtin:log 'level' must be a non-empty string");
                        return NoOpInstruction.Instance;
                    }
                    level = levelElement.GetString()!.Trim().ToLowerInvariant();
                }
            }

            var message = args;
            if (args.ValueKind == JsonValueKind.Object)
            {
                if (InstructionRuntime.TryGetProperty(args, "message", out var messageElement))
                    message = messageElement;
                else if (InstructionRuntime.TryGetProperty(args, "args", out var argsElement))
                    message = argsElement;
            }

            return new LogInstruction(message.Clone(), level);
        }

        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default)
        {
            string text;
            if (Message.ValueKind == JsonValueKind.Array)
            {
                var parts = new List<string>();
                foreach (var item in Message.EnumerateArray())
                {
                    InstructionRuntime.TryResolveValue(item, ctx, out var value, out var found);
                    parts.Add(found ? InstructionRuntime.ToDisplayText(value) : "null");
                }
                text = string.Join(" ", parts);
            }
            else
            {
                InstructionRuntime.TryResolveValue(Message, ctx, out var value, out var found);
                if (!found)
                {
                    Logger.LogWarning("Instruction builtin:log couldn't resolve the message value");
                    return Task.CompletedTask;
                }
                text = InstructionRuntime.ToDisplayText(value);
            }

            switch (Level)
            {
                case "info":
                    Logger.LogInfo(text);
                    break;
                case "warning":
                case "warn":
                    Logger.LogWarning(text);
                    break;
                case "error":
                    Logger.LogError(text);
                    break;
                case "debug":
                    Logger.LogDebug(text);
                    break;
                case "message":
                    Logger.LogMessage(text);
                    break;
                case "fatal":
                    Logger.LogFatal(text);
                    break;
                default:
                    Logger.LogWarning($"Instruction builtin:log has an unknown level '{Level}'");
                    Logger.LogInfo(text);
                    break;
            }

            return Task.CompletedTask;
        }
    }
}
