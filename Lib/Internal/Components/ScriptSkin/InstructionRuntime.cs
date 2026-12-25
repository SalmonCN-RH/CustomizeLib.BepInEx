using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using CustomizeLib.BepInEx.Internal.Tasks.ModReg;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal delegate Task InstructionCapability(InstructionContext ctx, JsonElement args, CancellationToken cancellation = default);

    internal static class InstructionCapabilities
    {
        private static Dictionary<string, InstructionCapability> Handlers { get; } = new(StringComparer.Ordinal);

        internal static void Register(string name, InstructionCapability handler)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Capability name cannot be empty", nameof(name));
            ArgumentNullException.ThrowIfNull(handler);

            if (Handlers.ContainsKey(name))
                Logger.LogWarning($"The instruction capability named {name} overrides an existing capability");

            Handlers[name] = handler;
        }

        internal static bool TryGet(string name, out InstructionCapability handler) =>
            Handlers.TryGetValue(name, out handler!);
    }

    internal sealed class NoOpInstruction : IInstruction
    {
        internal static NoOpInstruction Instance { get; } = new();

        private NoOpInstruction() { }

        public Task Execute(InstructionContext ctx, CancellationToken cancellation = default) => Task.CompletedTask;
    }

    internal static class InstructionRuntime
    {
        private sealed class GameRootSentinel
        {
            internal static GameRootSentinel Instance { get; } = new();
        }

        private static JsonElement NullElement { get; } = CreateNullElement();
        internal static JsonElement NullJsonElement => NullElement;

        private static readonly object TypeMapLock = new();
        private static Dictionary<string, Type>? TypeByFullName { get; set; }
        private static Dictionary<string, Type>? TypeByName { get; set; }

        private static JsonElement CreateNullElement()
        {
            using var document = JsonDocument.Parse("null");
            return document.RootElement.Clone();
        }

        private static void EnsureTypeMap()
        {
            if (TypeByFullName != null && TypeByName != null) return;
            lock (TypeMapLock)
            {
                if (TypeByFullName != null && TypeByName != null) return;

                var fullNameMap = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
                var nameMap = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
                foreach (var assembly in Utils.Type.GetAllAssemblies())
                {
                    foreach (var type in Utils.Type.GetAllTypes(assembly))
                    {
                        try
                        {
                            if (type.IsGenericTypeDefinition) continue;
                            if (!typeof(UnityEngine.Object).IsAssignableFrom(type)) continue;
                            if (!string.IsNullOrEmpty(type.FullName))
                                fullNameMap.TryAdd(type.FullName, type);
                            nameMap.TryAdd(type.Name, type);
                        }
                        catch
                        {
                        }
                    }
                }

                TypeByFullName = fullNameMap;
                TypeByName = nameMap;
            }
        }

        internal static bool TryResolveManagedType(string? name, string? fullName, out Type? type)
        {
            EnsureTypeMap();
            if (!string.IsNullOrEmpty(fullName) && TypeByFullName!.TryGetValue(fullName, out type))
                return true;
            if (!string.IsNullOrEmpty(name) && TypeByName!.TryGetValue(name, out type))
                return true;
            type = null;
            return false;
        }

        private static object? GetIl2CppTypeObject(object value)
        {
            try
            {
                var method = value.GetType().GetMethod(
                    "GetIl2CppType",
                    BindingFlags.Public | BindingFlags.Instance,
                    binder: null,
                    types: Type.EmptyTypes,
                    modifiers: null);
                return method?.Invoke(value, null);
            }
            catch
            {
                return null;
            }
        }

        private static bool TryGetIl2CppTypeNames(object il2CppType, out string name, out string fullName)
        {
            name = "";
            fullName = "";
            try
            {
                var type = il2CppType.GetType();
                var nameProperty = type.GetProperty("Name", BindingFlags.Public | BindingFlags.Instance);
                var fullNameProperty = type.GetProperty("FullName", BindingFlags.Public | BindingFlags.Instance);
                name = (nameProperty?.GetValue(il2CppType) as string) ??
                    (type.GetField("Name", BindingFlags.Public | BindingFlags.Instance)?.GetValue(il2CppType) as string) ?? "";
                fullName = (fullNameProperty?.GetValue(il2CppType) as string) ??
                    (type.GetField("FullName", BindingFlags.Public | BindingFlags.Instance)?.GetValue(il2CppType) as string) ?? "";
                return !string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(fullName);
            }
            catch
            {
                return false;
            }
        }

        internal static bool TryGetIl2CppTypeName(object value, out string name, out string fullName)
        {
            name = "";
            fullName = "";
            var il2CppType = GetIl2CppTypeObject(value);
            return il2CppType != null && TryGetIl2CppTypeNames(il2CppType, out name, out fullName);
        }

        internal static object? TryCastIl2CppObject(object value, Type targetType)
        {
            if (value is not Il2CppObjectBase il2CppObject) return null;
            if (targetType.IsInstanceOfType(value)) return value;

            try
            {
                var tryCast = typeof(Il2CppObjectBase)
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m =>
                        m.Name == "TryCast" &&
                        m.IsGenericMethodDefinition &&
                        m.GetGenericArguments().Length == 1 &&
                        m.GetParameters().Length == 0);
                return tryCast?.MakeGenericMethod(targetType).Invoke(il2CppObject, null);
            }
            catch
            {
                return null;
            }
        }

        internal static object? NormalizeObject(object? value)
        {
            if (value is not Il2CppObjectBase) return value;

            try
            {
                var runtimeType = value.GetType();
                var il2CppType = GetIl2CppTypeObject(value);
                if (il2CppType == null || !TryGetIl2CppTypeNames(il2CppType, out var il2Name, out var il2FullName))
                    return value;

                if (string.Equals(runtimeType.Name, il2Name, StringComparison.OrdinalIgnoreCase))
                    return value;

                if (!TryResolveManagedType(il2Name, il2FullName, out var managedType) || managedType == null)
                    return value;
                if (managedType.IsInstanceOfType(value)) return value;
                return TryCastIl2CppObject(value, managedType) ?? value;
            }
            catch
            {
                return value;
            }
        }

        internal static (string Name, string FullName) GetComponentTypeNames(object value)
        {
            var normalized = NormalizeObject(value) ?? value;
            var type = normalized.GetType();
            var name = type.Name;
            var fullName = type.FullName ?? name;

            if (TryGetIl2CppTypeName(value, out var il2Name, out var il2FullName) && !string.IsNullOrEmpty(il2Name))
            {
                if (string.Equals(name, "Object", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "Component", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "MonoBehaviour", StringComparison.OrdinalIgnoreCase))
                {
                    name = il2Name;
                    if (!string.IsNullOrEmpty(il2FullName)) fullName = il2FullName;
                }
            }

            return (name, fullName);
        }

        internal static GameObject? ToGameObject(object? value)
        {
            var normalized = NormalizeObject(value) ?? value;
            return normalized switch
            {
                GameObject gameObject => gameObject,
                Transform transform => transform.gameObject,
                Component component => component.gameObject,
                _ => null
            };
        }

        internal static bool TryGetOrAddComponent(GameObject target, object sourceComponent,
            out object? targetComponent, out string? error)
        {
            targetComponent = null;
            error = null;

            var source = NormalizeObject(sourceComponent) ?? sourceComponent;
            if (source is not Component sourceTyped)
            {
                error = "Source object is not a Component";
                return false;
            }

            foreach (var existing in target.GetComponents<Component>())
            {
                if (existing == null) continue;
                if (ComponentTypesMatch(existing, source))
                {
                    targetComponent = NormalizeObject(existing) ?? existing;
                    return true;
                }
            }

            try
            {
                var added = target.AddComponent(sourceTyped.GetIl2CppType());
                if (added != null)
                {
                    targetComponent = NormalizeObject(added) ?? added;
                    return true;
                }
                error = $"Failed to add component {GetComponentTypeNames(source).Name}";
                return false;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        private static bool ComponentTypesMatch(object left, object right)
        {
            var leftType = (NormalizeObject(left) ?? left).GetType();
            var rightType = (NormalizeObject(right) ?? right).GetType();
            if (leftType == rightType) return true;
            if (string.Equals(leftType.Name, rightType.Name, StringComparison.OrdinalIgnoreCase)) return true;

            var leftIl2 = GetIl2CppTypeObject(left);
            var rightIl2 = GetIl2CppTypeObject(right);
            if (leftIl2 == null || rightIl2 == null) return false;
            if (!TryGetIl2CppTypeNames(leftIl2, out var leftName, out var leftFullName) ||
                !TryGetIl2CppTypeNames(rightIl2, out var rightName, out var rightFullName))
                return false;
            if (!string.IsNullOrEmpty(leftFullName) &&
                string.Equals(leftFullName, rightFullName, StringComparison.OrdinalIgnoreCase))
                return true;
            return !string.IsNullOrEmpty(leftName) &&
                string.Equals(leftName, rightName, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsKnownSource(string source)
        {
            return source.Trim() switch
            {
                "context" => true,
                "prefab" or "preview" or "plant" => true,
                "bundle" => true,
                "game_app" or "resources_manager" or "gameapp" or "resourcesmanager" or "resources" => true,
                _ => false
            };
        }

        internal static bool IsKnownSourceIgnoringCase(string source)
        {
            return source.Trim().ToLowerInvariant() switch
            {
                "context" => true,
                "prefab" or "preview" or "plant" => true,
                "bundle" => true,
                "game_app" or "resources_manager" or "gameapp" or "resourcesmanager" or "resources" => true,
                _ => false
            };
        }

        internal static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                if (element.TryGetProperty(name, out value)) return true;
                var normalizedName = NormalizeJsonKey(name);
                foreach (var property in element.EnumerateObject())
                {
                    if (!string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(NormalizeJsonKey(property.Name), normalizedName, StringComparison.Ordinal)) continue;
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static string NormalizeJsonKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var builder = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var ch = name[i];
                if (char.IsUpper(ch))
                {
                    if (i > 0 && name[i - 1] != '_') builder.Append('_');
                    builder.Append(char.ToLowerInvariant(ch));
                }
                else
                {
                    builder.Append(char.ToLowerInvariant(ch));
                }
            }
            return builder.ToString();
        }

        internal static List<InstructionCall> ParseCalls(JsonElement element)
        {
            var calls = new List<InstructionCall>();
            if (element.ValueKind != JsonValueKind.Array) return calls;

            foreach (var item in element.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;

                string? target = null;
                if (TryGetProperty(item, "target", out var targetElement) && targetElement.ValueKind == JsonValueKind.String)
                    target = targetElement.GetString();
                else if (TryGetProperty(item, "instruction", out var instructionElement) &&
                    instructionElement.ValueKind == JsonValueKind.String)
                    target = instructionElement.GetString();

                if (string.IsNullOrWhiteSpace(target)) continue;

                JsonElement? args = null;
                if (TryGetProperty(item, "args", out var argsElement))
                    args = argsElement.Clone();

                calls.Add(new InstructionCall
                {
                    Target = target!,
                    Args = args
                });
            }

            return calls;
        }

        internal static async Task ExecuteCalls(IReadOnlyList<InstructionCall> calls, InstructionContext ctx,
            CancellationToken cancellation)
        {
            foreach (var call in calls)
            {
                cancellation.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(call.Target)) continue;

                try
                {
                    if (!InstructionMgr.TryCreate(call.Target, call.Args, out var instruction))
                    {
                        Logger.LogWarning($"Can't find an instruction named {call.Target} in the currently defined instructions");
                        continue;
                    }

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
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    Logger.LogError(
                        $"An exception occurred while executing instruction {call.Target}:\n" +
                        $"{Utils.Exception.FormatException(e)}");
                }
            }
        }

        internal static bool TryResolveValue(JsonElement template, InstructionContext ctx, out object? value, out bool found)
        {
            if (template.ValueKind == JsonValueKind.Object)
            {
                var count = 0;
                JsonProperty single = default;
                foreach (var property in template.EnumerateObject())
                {
                    single = property;
                    count++;
                    if (count > 1) break;
                }

                if (count == 1)
                {
                    var name = single.Name;
                    if (string.Equals(name, "literal", StringComparison.OrdinalIgnoreCase))
                    {
                        value = single.Value.ValueKind == JsonValueKind.Undefined ? NullElement : single.Value.Clone();
                        found = true;
                        return true;
                    }

                    if (single.Value.ValueKind == JsonValueKind.String)
                    {
                        var path = single.Value.GetString() ?? "";
                        if (string.Equals(name, "child", StringComparison.OrdinalIgnoreCase))
                            return TryResolveSourcePath(ctx, "prefab", path, out value, out found);

                        if (string.Equals(name, "path", StringComparison.OrdinalIgnoreCase))
                            return TryResolvePath(ctx, path, out value, out found);

                        var source = name.Trim();
                        if (IsKnownSource(source))
                            return TryResolveSourcePath(ctx, source, path, out value, out found);
                    }
                }
            }

            value = template.ValueKind == JsonValueKind.Undefined ? NullElement : template.Clone();
            found = true;
            return true;
        }

        internal static bool TryResolvePath(InstructionContext ctx, string path, out object? value, out bool found)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                value = null;
                found = false;
                return false;
            }

            var dot = path.IndexOf('.');
            var rootToken = dot >= 0 ? path[..dot] : path;
            var rest = dot >= 0 ? path[(dot + 1)..] : "";

            if (IsKnownSource(rootToken))
                return TryResolveSourcePath(ctx, rootToken, rest, out value, out found);

            if (IsKnownSourceIgnoringCase(rootToken))
            {
                Logger.LogWarning($"Source names are case-sensitive and must be lowercase: '{rootToken}'");
                value = null;
                found = false;
                return false;
            }

            return TryResolveStatePath(ctx, path, out value, out found);
        }

        internal static bool TryResolveSourcePath(InstructionContext ctx, string source, string path,
            out object? value, out bool found)
        {
            var normalized = source.Trim();
            switch (normalized)
            {
                case "context":
                    return TryResolveStatePath(ctx, path, out value, out found);
                case "resources":
                {
                    if (string.IsNullOrEmpty(path))
                    {
                        value = null;
                        found = false;
                        return false;
                    }

                    try
                    {
                        var loaded = Resources.Load(path, typeof(UnityEngine.Object).Il2CppType());
                        if (loaded != null)
                        {
                            value = NormalizeObject(loaded) ?? loaded;
                            found = true;
                            return true;
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.LogWarning($"Failed to load resource '{path}': {e.Message}");
                    }

                    value = null;
                    found = false;
                    return false;
                }
            }

            object? root;
            switch (normalized)
            {
                case "prefab":
                    root = ctx.Prefab;
                    break;
                case "preview":
                    root = ctx.Preview;
                    break;
                case "plant":
                    root = TryGetPlant(ctx);
                    break;
                case "bundle":
                    root = ctx.Bundle;
                    break;
                case "game_app":
                case "gameapp":
                    root = GameRootSentinel.Instance;
                    break;
                case "resources_manager":
                case "resourcesmanager":
                    root = TryGetResourcesManager();
                    break;
                default:
                    value = null;
                    found = false;
                    return false;
            }

            if (root == null)
            {
                value = null;
                found = false;
                return false;
            }

            if (string.IsNullOrEmpty(path))
            {
                value = root;
                found = true;
                return true;
            }

            if (TryGetPath(root, path, out value))
            {
                found = true;
                return true;
            }

            value = null;
            found = false;
            return false;
        }

        internal static bool TryResolveStatePath(InstructionContext ctx, string path, out object? value, out bool found)
        {
            if (ctx.States.TryGetValue(path, out value))
            {
                found = true;
                return true;
            }

            var dot = path.IndexOf('.');
            if (dot > 0 && ctx.States.TryGetValue(path[..dot], out var root) &&
                TryGetPath(root, path[(dot + 1)..], out value))
            {
                found = true;
                return true;
            }

            value = null;
            found = false;
            return false;
        }

        internal static bool TryGetPath(object? root, string path, out object? value)
        {
            value = root;
            if (string.IsNullOrEmpty(path)) return true;

            foreach (var segment in path.Split('.'))
            {
                if (string.IsNullOrEmpty(segment) || value == null)
                {
                    value = null;
                    return false;
                }

                if (!TryStepPath(value, segment, out value))
                {
                    value = null;
                    return false;
                }
            }

            return true;
        }

        private static bool TryStepPath(object current, string segment, out object? value)
        {
            value = null;
            if (string.IsNullOrEmpty(segment)) return false;

            if (current is Il2CppObjectBase)
                current = NormalizeObject(current) ?? current;

            switch (current)
            {
                case JsonElement element:
                    if (element.ValueKind == JsonValueKind.Object)
                    {
                        if (TryGetProperty(element, segment, out var property))
                        {
                            value = property.Clone();
                            return true;
                        }
                        return false;
                    }

                    if (element.ValueKind == JsonValueKind.Array &&
                        int.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var jsonIndex) &&
                        jsonIndex >= 0 && jsonIndex < element.GetArrayLength())
                    {
                        value = element[jsonIndex].Clone();
                        return true;
                    }
                    return false;
                case string:
                    return false;
            }

            if (ReferenceEquals(current, GameRootSentinel.Instance))
                return TryGetGameMember(segment, out value);

            if (current is GameObject || current is Transform || current is Component)
            {
                if (TryStepUnityObject(current, segment, out value)) return true;
            }

            if (current is IDictionary dictionary && TryGetDictionaryValue(dictionary, segment, out value))
                return true;

            if (current is IList list && TryGetListValue(list, segment, out value))
                return true;

            if (TryGetDictionaryLikeValue(current, segment, out value)) return true;
            if (TryGetListLikeValue(current, segment, out value)) return true;
            if (TryGetMember(current, segment, out value)) return true;

            value = null;
            return false;
        }

        private static bool TryStepUnityObject(object current, string segment, out object? value)
        {
            value = null;
            GameObject? gameObject;
            Transform? transform;

            switch (current)
            {
                case GameObject go:
                    gameObject = go;
                    transform = go.transform;
                    break;
                case Transform t:
                    gameObject = t.gameObject;
                    transform = t;
                    break;
                case Component component:
                    gameObject = component.gameObject;
                    transform = component.transform;
                    break;
                default:
                    return false;
            }

            if (segment[0] == '@')
            {
                var componentName = segment[1..];
                if (string.IsNullOrEmpty(componentName)) return false;
                return TryGetComponentByName(gameObject, componentName, out value);
            }

            if (TryGetMember(current, segment, out value)) return true;

            if (TryFindChildTransform(transform, segment, out var child))
            {
                value = child;
                return true;
            }

            return false;
        }

        private static bool TryGetGameMember(string name, out object? value)
        {
            value = null;
            var type = typeof(GameAPP);
            var property = FindReadableProperty(type, name, BindingFlags.Public | BindingFlags.Static);
            if (property != null)
            {
                try
                {
                    value = property.GetValue(null);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.LogWarning($"Failed to read GameAPP.{property.Name}: {e.Message}");
                }
            }

            var field = FindField(type, name, BindingFlags.Public | BindingFlags.Static);
            if (field != null)
            {
                try
                {
                    value = field.GetValue(null);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.LogWarning($"Failed to read GameAPP.{field.Name}: {e.Message}");
                }
            }

            var instanceProperty = FindReadableProperty(type, "Instance", BindingFlags.Public | BindingFlags.Static);
            if (instanceProperty != null)
            {
                try
                {
                    var instance = instanceProperty.GetValue(null);
                    if (instance != null && TryGetMember(instance, name, out value))
                        return true;
                }
                catch
                {
                }
            }

            value = null;
            return false;
        }

        private static bool TryGetMember(object target, string name, out object? value)
        {
            value = null;
            var type = target.GetType();
            if (IsUnsafeType(type)) return false;

            var property = FindReadableProperty(type, name, BindingFlags.Public | BindingFlags.Instance);
            if (property != null)
            {
                try
                {
                    value = property.GetValue(target);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.LogWarning($"Failed to read property {type.Name}.{property.Name}: {e.Message}");
                    return false;
                }
            }

            var field = FindField(type, name, BindingFlags.Public | BindingFlags.Instance);
            if (field != null)
            {
                try
                {
                    value = field.GetValue(target);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.LogWarning($"Failed to read field {type.Name}.{field.Name}: {e.Message}");
                    return false;
                }
            }

            return false;
        }

        private static PropertyInfo? FindReadableProperty(Type type, string name, BindingFlags flags)
        {
            return type.GetProperties(flags)
                .FirstOrDefault(p =>
                    p.CanRead &&
                    p.GetIndexParameters().Length == 0 &&
                    string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static FieldInfo? FindField(Type type, string name, BindingFlags flags)
        {
            return type.GetFields(flags)
                .FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static bool TryGetDictionaryValue(IDictionary dictionary, string segment, out object? value)
        {
            value = null;
            object? matchedKey = null;
            try
            {
                foreach (var key in dictionary.Keys)
                {
                    if (!MatchesKey(key, segment)) continue;
                    matchedKey = key;
                    break;
                }
            }
            catch
            {
                return false;
            }

            if (matchedKey == null) return false;

            try
            {
                value = dictionary[matchedKey];
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetListValue(IList list, string segment, out object? value)
        {
            value = null;
            if (!int.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) ||
                index < 0)
                return false;

            try
            {
                if (index >= list.Count) return false;
                value = list[index];
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetDictionaryLikeValue(object current, string segment, out object? value)
        {
            value = null;
            var type = current.GetType();
            if (IsUnsafeType(type)) return false;

            var tryGetValue = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m =>
                {
                    if (m.Name != "TryGetValue") return false;
                    var parameters = m.GetParameters();
                    return parameters.Length == 2 && parameters[1].ParameterType.IsByRef;
                });

            if (tryGetValue != null)
            {
                var parameters = tryGetValue.GetParameters();
                if (TryConvertStringToType(segment, parameters[0].ParameterType, out var key))
                {
                    try
                    {
                        var args = new object?[] { key, null };
                        if (tryGetValue.Invoke(current, args) is true)
                        {
                            value = args[1];
                            return true;
                        }
                        return false;
                    }
                    catch
                    {
                    }
                }
            }

            var keysProperty = FindReadableProperty(type, "Keys", BindingFlags.Public | BindingFlags.Instance);
            if (keysProperty == null) return false;

            var indexer = FindIndexer(type, 1, out _);
            if (indexer == null || !indexer.CanRead) return false;

            object? keys;
            try
            {
                keys = keysProperty.GetValue(current);
            }
            catch
            {
                return false;
            }
            if (keys == null) return false;

            foreach (var key in EnumerateReflectionItems(keys, 2048))
            {
                if (!MatchesKey(key, segment)) continue;
                try
                {
                    value = indexer.GetValue(current, [key]);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        private static bool TryGetListLikeValue(object current, string segment, out object? value)
        {
            value = null;
            if (!int.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) || index < 0)
                return false;

            var type = current.GetType();
            if (IsUnsafeType(type)) return false;

            var indexer = FindIndexer(type, 1, out _, typeof(int));
            if (indexer == null || !indexer.CanRead) return false;

            var countProperty = FindReadableProperty(type, "Count", BindingFlags.Public | BindingFlags.Instance);
            if (countProperty != null && countProperty.PropertyType == typeof(int))
            {
                try
                {
                    var count = (int)(countProperty.GetValue(current) ?? 0);
                    if (index >= count) return false;
                }
                catch
                {
                    return false;
                }
            }

            try
            {
                value = indexer.GetValue(current, [index]);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static PropertyInfo? FindIndexer(Type type, int parameterCount, out Type parameterType, Type? requiredType = null)
        {
            PropertyInfo? fallback = null;
            var fallbackType = typeof(object);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var parameters = property.GetIndexParameters();
                if (parameters.Length != parameterCount) continue;
                if (requiredType != null && parameters[0].ParameterType != requiredType) continue;
                if (property.Name == "Item")
                {
                    parameterType = parameters[0].ParameterType;
                    return property;
                }
                if (fallback == null)
                {
                    fallback = property;
                    fallbackType = parameters[0].ParameterType;
                }
            }

            parameterType = fallbackType;
            return fallback;
        }

        private static bool TryGetComponentByName(GameObject gameObject, string name, out object? value)
        {
            value = null;
            Component[] components;
            try
            {
                components = gameObject.GetComponents<Component>();
            }
            catch
            {
                return false;
            }

            foreach (var component in components)
            {
                if (component == null) continue;
                var typeName = component.GetType().Name;
                if (string.Equals(typeName, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = NormalizeObject(component) ?? component;
                    return true;
                }

                try
                {
                    var il2CppType = component.GetIl2CppType();
                    if (il2CppType != null &&
                        (string.Equals(il2CppType.Name, name, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(il2CppType.FullName, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        value = NormalizeObject(component) ?? component;
                        return true;
                    }
                }
                catch
                {
                }
            }

            return false;
        }

        private static object? TryGetComponentByType(GameObject gameObject, Type componentType)
        {
            try
            {
                var generic = typeof(GameObject).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m =>
                        m.Name == "GetComponent" &&
                        m.IsGenericMethodDefinition &&
                        m.GetGenericArguments().Length == 1 &&
                        m.GetParameters().Length == 0);
                if (generic != null)
                {
                    var result = generic.MakeGenericMethod(componentType).Invoke(gameObject, null);
                    if (result != null) return NormalizeObject(result) ?? result;
                }
            }
            catch
            {
            }

            try
            {
                var result = gameObject.GetComponent(componentType.Il2CppType());
                if (result != null && componentType.IsInstanceOfType(result))
                    return NormalizeObject(result) ?? result;
            }
            catch
            {
            }

            return null;
        }

        private static bool TryFindChildTransform(Transform root, string path, out Transform? child)
        {
            child = null;
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;

            var current = root;
            foreach (var part in parts)
            {
                Transform? next = null;
                for (var i = 0; i < current.childCount; i++)
                {
                    var candidate = current.GetChild(i);
                    if (candidate == null) continue;
                    if (candidate.name == part)
                    {
                        next = candidate;
                        break;
                    }
                    if (next == null && string.Equals(candidate.name, part, StringComparison.OrdinalIgnoreCase))
                        next = candidate;
                }

                if (next == null) return false;
                current = next;
            }

            child = current;
            return true;
        }

        private static bool MatchesKey(object? key, string segment)
        {
            if (key == null) return false;
            if (key is string text)
                return string.Equals(text, segment, StringComparison.OrdinalIgnoreCase);

            if (key is Enum)
            {
                if (string.Equals(key.ToString(), segment, StringComparison.OrdinalIgnoreCase)) return true;
                try
                {
                    var numeric = Convert.ToInt64(key, CultureInfo.InvariantCulture);
                    if (string.Equals(numeric.ToString(CultureInfo.InvariantCulture), segment, StringComparison.Ordinal))
                        return true;
                }
                catch
                {
                }
                return false;
            }

            try
            {
                if (key is IConvertible convertible)
                {
                    var valueText = convertible.ToString(CultureInfo.InvariantCulture);
                    if (string.Equals(valueText, segment, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch
            {
            }

            return string.Equals(key.ToString(), segment, StringComparison.OrdinalIgnoreCase);
        }

        private static Plant? TryGetPlant(InstructionContext ctx)
        {
            if (ctx.Prefab == null) return null;
            try
            {
                var plant = ctx.Prefab.GetComponent<Plant>();
                if (plant != null) return plant;
                return ctx.Prefab.GetComponentInChildren<Plant>(true);
            }
            catch
            {
                return null;
            }
        }

        private static ResourcesManager? TryGetResourcesManager()
        {
            try
            {
                return GameAPP.resourcesManager;
            }
            catch
            {
                return null;
            }
        }

        internal static List<object?> EnumerateReflectionItems(object source, int maxItems)
        {
            var result = new List<object?>();
            if (source is string) return result;

            if (source is IEnumerable enumerable)
            {
                try
                {
                    foreach (var item in enumerable)
                    {
                        result.Add(item);
                        if (result.Count > maxItems) break;
                    }
                }
                catch (Exception e)
                {
                    Logger.LogWarning($"Failed to enumerate collection: {e.Message}");
                }
                return result;
            }

            var type = source.GetType();
            if (IsUnsafeType(type)) return result;

            var getEnumerator = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "GetEnumerator" && m.GetParameters().Length == 0);
            if (getEnumerator == null) return result;

            object? enumerator = null;
            try
            {
                enumerator = getEnumerator.Invoke(source, null);
                if (enumerator == null) return result;
                var enumeratorType = enumerator.GetType();
                var moveNext = enumeratorType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "MoveNext" && m.GetParameters().Length == 0);
                var currentProperty = FindReadableProperty(enumeratorType, "Current", BindingFlags.Public | BindingFlags.Instance);
                if (moveNext == null || currentProperty == null) return result;

                while (result.Count <= maxItems)
                {
                    var moved = moveNext.Invoke(enumerator, null);
                    if (moved is not true) break;
                    result.Add(currentProperty.GetValue(enumerator));
                }
            }
            catch (Exception e)
            {
                Logger.LogWarning($"Failed to enumerate collection: {e.Message}");
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }

            return result;
        }

        internal static List<object?> EnumerateDictionaryEntries(object source, int maxItems)
        {
            var result = new List<object?>();
            var type = source.GetType();
            if (IsUnsafeType(type)) return result;

            var keysProperty = FindReadableProperty(type, "Keys", BindingFlags.Public | BindingFlags.Instance);
            var indexer = FindIndexer(type, 1, out _);
            if (keysProperty == null || indexer == null || !indexer.CanRead) return result;

            object? keys;
            try
            {
                keys = keysProperty.GetValue(source);
            }
            catch
            {
                return result;
            }
            if (keys == null) return result;

            foreach (var key in EnumerateReflectionItems(keys, maxItems))
            {
                object? value;
                try
                {
                    value = indexer.GetValue(source, [key]);
                }
                catch
                {
                    continue;
                }

                result.Add(new Dictionary<string, object?>
                {
                    ["key"] = key,
                    ["value"] = value
                });

                if (result.Count > maxItems) break;
            }

            return result;
        }

        internal static bool IsDictionaryLike(object source)
        {
            var type = source.GetType();
            if (IsUnsafeType(type)) return false;
            var keysProperty = FindReadableProperty(type, "Keys", BindingFlags.Public | BindingFlags.Instance);
            var indexer = FindIndexer(type, 1, out _);
            return keysProperty != null && indexer != null && indexer.CanRead;
        }

        internal static bool TryGetCollectionCount(object? value, out int count)
        {
            count = 0;
            if (value == null) return false;
            if (value is string || value is JsonElement) return false;
            if (value is ICollection collection)
            {
                count = collection.Count;
                return true;
            }
            if (value is IDictionary dictionary)
            {
                count = dictionary.Count;
                return true;
            }

            var type = value.GetType();
            if (IsUnsafeType(type)) return false;
            var countProperty = FindReadableProperty(type, "Count", BindingFlags.Public | BindingFlags.Instance);
            if (countProperty == null || countProperty.PropertyType != typeof(int)) return false;
            try
            {
                count = (int)(countProperty.GetValue(value) ?? 0);
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static JsonElement ToJsonElement(object? value)
        {
            if (value == null) return NullElement;
            if (value is JsonElement element)
                return element.ValueKind == JsonValueKind.Undefined ? NullElement : element.Clone();

            try
            {
                return JsonSerializer.SerializeToElement(value, value.GetType());
            }
            catch
            {
                try
                {
                    return JsonSerializer.SerializeToElement(ToDisplayText(value));
                }
                catch
                {
                    return NullElement;
                }
            }
        }

        internal static string ToDisplayText(object? value)
        {
            if (value == null) return "null";

            if (value is JsonElement element)
            {
                return element.ValueKind switch
                {
                    JsonValueKind.String => element.GetString() ?? "",
                    JsonValueKind.Null or JsonValueKind.Undefined => "null",
                    _ => element.GetRawText()
                };
            }

            if (value is string text) return text;
            if (value is bool boolean) return boolean ? "true" : "false";
            if (value is IFormattable formattable) return formattable.ToString(null, CultureInfo.InvariantCulture);

            try
            {
                return JsonSerializer.Serialize(value, value.GetType());
            }
            catch
            {
                return value.ToString() ?? "";
            }
        }

        internal static bool TryGetNumber(object? value, out double number)
        {
            number = 0;
            switch (value)
            {
                case null:
                case bool:
                case string:
                    return false;
                case JsonElement element:
                    return element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out number);
            }

            try
            {
                if (value is IConvertible convertible)
                {
                    number = convertible.ToDouble(CultureInfo.InvariantCulture);
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        internal static bool TryGetString(object? value, out string text)
        {
            switch (value)
            {
                case string str:
                    text = str;
                    return true;
                case JsonElement element when element.ValueKind == JsonValueKind.String:
                    text = element.GetString() ?? "";
                    return true;
                default:
                    text = "";
                    return false;
            }
        }

        internal static bool AreEqual(object? left, bool leftFound, object? right, bool rightFound)
        {
            if (!leftFound || !rightFound) return !leftFound && !rightFound;
            if (left == null || right == null) return left == null && right == null;
            if (ReferenceEquals(left, right)) return true;

            if (TryGetNumericComparison(left, right, out var leftNumber, out var rightNumber))
                return leftNumber == rightNumber;

            if (TryGetString(left, out var leftText) && TryGetString(right, out var rightText))
                return string.Equals(leftText, rightText, StringComparison.Ordinal);

            if (left is UnityEngine.Object leftObject && right is UnityEngine.Object rightObject)
            {
                try
                {
                    if (Equals(leftObject, rightObject)) return true;
                }
                catch
                {
                }
            }

            return JsonEquals(ToJsonElement(left), ToJsonElement(right));
        }

        internal static int? Compare(object? left, bool leftFound, object? right, bool rightFound)
        {
            if (!leftFound || !rightFound) return null;

            if (TryGetNumericComparison(left, right, out var leftNumber, out var rightNumber))
                return leftNumber < rightNumber ? -1 : leftNumber > rightNumber ? 1 : 0;

            if (TryGetString(left, out var leftText) && TryGetString(right, out var rightText))
                return Math.Sign(string.CompareOrdinal(leftText, rightText));

            return null;
        }

        private static bool TryGetNumericComparison(object? left, object? right, out double leftNumber, out double rightNumber)
        {
            leftNumber = 0;
            rightNumber = 0;

            if (!TryGetNumber(left, out leftNumber) && !TryGetNumber(right, out rightNumber))
                return false;

            if (TryGetNumber(left, out leftNumber) && TryGetNumber(right, out rightNumber))
                return true;

            if (TryGetNumber(left, out leftNumber) && TryGetLooseNumber(right, out rightNumber))
                return true;

            return TryGetLooseNumber(left, out leftNumber) && TryGetNumber(right, out rightNumber);
        }

        private static bool TryGetLooseNumber(object? value, out double number)
        {
            number = 0;
            if (TryGetNumber(value, out number)) return true;
            return TryGetString(value, out var text) &&
                double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        internal static bool Contains(object? left, bool leftFound, object? right, bool rightFound)
        {
            if (!leftFound || !rightFound) return false;

            if (TryGetString(left, out var leftText))
                return right != null && TryGetString(right, out var rightText) &&
                    leftText.Contains(rightText, StringComparison.Ordinal);

            var rightJson = ToJsonElement(right);
            if (left is JsonElement element)
            {
                if (element.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in element.EnumerateArray())
                        if (JsonEquals(item, rightJson)) return true;
                    return false;
                }

                if (element.ValueKind == JsonValueKind.Object)
                    return TryGetString(right, out var propertyName) && TryGetProperty(element, propertyName, out _);
            }

            if (left is IDictionary dictionary)
            {
                foreach (var item in dictionary.Values)
                    if (AreEqual(item, true, right, rightFound)) return true;
                return false;
            }

            if (left is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                    if (AreEqual(item is JsonElement je ? je.Clone() : item, true, right, rightFound)) return true;
                return false;
            }

            if (left is object && IsDictionaryLike(left))
            {
                foreach (var entry in EnumerateDictionaryEntries(left, 2048))
                {
                    if (entry is IDictionary<string, object?> map && map.TryGetValue("value", out var item) &&
                        AreEqual(item, true, right, rightFound))
                        return true;
                }
                return false;
            }

            return false;
        }

        internal static bool IsTruthy(object? value)
        {
            switch (value)
            {
                case null:
                    return false;
                case bool boolean:
                    return boolean;
                case string text:
                    return text.Length > 0;
                case JsonElement element:
                    return element.ValueKind switch
                    {
                        JsonValueKind.True => true,
                        JsonValueKind.False or JsonValueKind.Null or JsonValueKind.Undefined => false,
                        JsonValueKind.Number => element.TryGetDouble(out var number) && number != 0,
                        JsonValueKind.String => (element.GetString() ?? "").Length > 0,
                        JsonValueKind.Array => element.GetArrayLength() > 0,
                        JsonValueKind.Object => element.EnumerateObject().Any(),
                        _ => false
                    };
            }

            if (TryGetNumber(value, out var numeric)) return numeric != 0;

            if (TryGetCollectionCount(value, out var count)) return count > 0;

            if (value is IEnumerable enumerable)
            {
                foreach (var _ in enumerable) return true;
                return false;
            }

            return true;
        }

        internal static bool IsEmpty(object? value)
        {
            switch (value)
            {
                case null:
                    return true;
                case string text:
                    return text.Length == 0;
                case JsonElement element:
                    return element.ValueKind switch
                    {
                        JsonValueKind.Null or JsonValueKind.Undefined => true,
                        JsonValueKind.String => (element.GetString() ?? "").Length == 0,
                        JsonValueKind.Array => element.GetArrayLength() == 0,
                        JsonValueKind.Object => !element.EnumerateObject().Any(),
                        _ => false
                    };
            }

            if (TryGetCollectionCount(value, out var count)) return count == 0;

            if (value is IEnumerable enumerable)
            {
                foreach (var _ in enumerable) return false;
                return true;
            }

            return false;
        }

        internal static bool TrySetPath(InstructionContext ctx, string path, object? value, out string? error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "path is empty";
                return false;
            }

            var segments = path.Split('.');
            var rootToken = segments[0].Trim();
            object? root;
            int index;
            var isStateRoot = false;

            switch (rootToken)
            {
                case "context":
                    root = ctx.States;
                    index = 1;
                    isStateRoot = true;
                    break;
                case "prefab":
                    root = ctx.Prefab;
                    index = 1;
                    break;
                case "preview":
                    root = ctx.Preview;
                    index = 1;
                    break;
                case "plant":
                    root = TryGetPlant(ctx);
                    index = 1;
                    break;
                default:
                    if (IsKnownSource(rootToken))
                    {
                        error = $"Target root '{segments[0]}' is read-only";
                        return false;
                    }
                    if (IsKnownSourceIgnoringCase(rootToken))
                    {
                        error = $"Source names are case-sensitive and must be lowercase: '{segments[0]}'";
                        return false;
                    }
                    root = ctx.States;
                    index = 0;
                    isStateRoot = true;
                    break;
            }

            if (root == null)
            {
                error = $"Target root '{segments[0]}' is not available";
                return false;
            }

            if (segments.Length <= index)
            {
                error = "Cannot replace the target root itself";
                return false;
            }

            if (isStateRoot && segments.Length > index + 1)
            {
                error = "Cannot mutate members of state values through path; set state keys directly";
                return false;
            }

            var parent = root;
            for (var i = index; i < segments.Length - 1; i++)
            {
                if (parent == null || string.IsNullOrEmpty(segments[i]))
                {
                    error = $"Can't find target path segment '{segments[i]}'";
                    return false;
                }

                if (!TryStepPath(parent, segments[i], out parent))
                {
                    error = $"Can't find target path segment '{segments[i]}'";
                    return false;
                }
            }

            var member = segments[^1];
            if (parent == null || string.IsNullOrEmpty(member))
            {
                error = "Target path is invalid";
                return false;
            }

            if (parent is IDictionary dictionary)
            {
                object? key = member;
                foreach (var existingKey in dictionary.Keys)
                {
                    if (existingKey is string existing && string.Equals(existing, member, StringComparison.OrdinalIgnoreCase))
                    {
                        key = existingKey;
                        break;
                    }
                }

                try
                {
                    dictionary[key!] = InstructionRuntimeToSetValue(value);
                    return true;
                }
                catch (Exception e)
                {
                    error = $"Failed to set dictionary entry '{member}': {e.Message}";
                    return false;
                }
            }

            if (parent is IList list)
            {
                if (!int.TryParse(member, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ||
                    i < 0 || i >= list.Count)
                {
                    error = $"List index '{member}' is invalid";
                    return false;
                }

                try
                {
                    list[i] = InstructionRuntimeToSetValue(value);
                    return true;
                }
                catch (Exception e)
                {
                    error = $"Failed to set list item {i}: {e.Message}";
                    return false;
                }
            }

            return TrySetMember(parent, member, value, out error);
        }

        private static object? InstructionRuntimeToSetValue(object? value)
        {
            if (value is JsonElement element)
                return element.ValueKind == JsonValueKind.Undefined ? NullElement : element.Clone();
            return value;
        }

        private static bool TrySetMember(object target, string name, object? value, out string? error)
        {
            error = null;
            var type = target.GetType();
            if (IsUnsafeType(type))
            {
                error = $"Type {type.Name} is not writable";
                return false;
            }

            if (type.IsValueType)
            {
                error = $"Cannot modify value-type {type.Name} in place";
                return false;
            }

            if (target is GameRootSentinel)
            {
                error = "GameAPP is read-only";
                return false;
            }

            var property = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p =>
                    p.GetIndexParameters().Length == 0 &&
                    string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (property != null)
            {
                if (!property.CanWrite || property.SetMethod == null)
                {
                    error = $"Property {type.Name}.{property.Name} is read-only";
                    return false;
                }

                if (!TryConvertValue(value, property.PropertyType, out var converted, out var conversionError))
                {
                    error = $"Property {type.Name}.{property.Name}: {conversionError}";
                    return false;
                }

                try
                {
                    property.SetValue(target, converted);
                    return true;
                }
                catch (Exception e)
                {
                    error = $"Failed to set property {type.Name}.{property.Name}: {e.Message}";
                    return false;
                }
            }

            var field = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
            if (field != null)
            {
                if (field.IsInitOnly || field.IsLiteral)
                {
                    error = $"Field {type.Name}.{field.Name} is read-only";
                    return false;
                }

                if (!TryConvertValue(value, field.FieldType, out var converted, out var conversionError))
                {
                    error = $"Field {type.Name}.{field.Name}: {conversionError}";
                    return false;
                }

                try
                {
                    field.SetValue(target, converted);
                    return true;
                }
                catch (Exception e)
                {
                    error = $"Failed to set field {type.Name}.{field.Name}: {e.Message}";
                    return false;
                }
            }

            error = $"Member '{name}' was not found on type {type.Name}";
            return false;
        }

        internal static bool TryConvertValue(object? value, Type targetType, out object? converted, out string? error)
        {
            converted = null;
            error = null;

            if (targetType == typeof(object))
            {
                converted = value is JsonElement je ? InstructionRuntimeToSetValue(je) : value;
                return true;
            }

            if (value == null)
            {
                if (!targetType.IsValueType || Nullable.GetUnderlyingType(targetType) != null)
                {
                    converted = null;
                    return true;
                }
                error = $"null cannot be assigned to {targetType.Name}";
                return false;
            }

            if (targetType.IsInstanceOfType(value))
            {
                converted = value;
                return true;
            }

            if (value is JsonElement element)
            {
                if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    if (!targetType.IsValueType || Nullable.GetUnderlyingType(targetType) != null)
                    {
                        converted = null;
                        return true;
                    }
                    error = $"JSON null cannot be assigned to {targetType.Name}";
                    return false;
                }

                if (targetType == typeof(JsonElement))
                {
                    converted = element.Clone();
                    return true;
                }

                if (targetType == typeof(string))
                {
                    converted = element.ValueKind == JsonValueKind.String
                        ? element.GetString() ?? ""
                        : element.GetRawText();
                    return true;
                }

                if (targetType == typeof(bool))
                {
                    if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    {
                        converted = element.GetBoolean();
                        return true;
                    }
                    if (element.ValueKind == JsonValueKind.String &&
                        bool.TryParse(element.GetString(), out var boolean))
                    {
                        converted = boolean;
                        return true;
                    }
                    error = $"Can't convert JSON {element.ValueKind} to Boolean";
                    return false;
                }

                if (element.ValueKind == JsonValueKind.String &&
                    TryConvertStringToType(element.GetString() ?? "", targetType, out converted))
                    return true;

                if (element.ValueKind == JsonValueKind.Number &&
                    TryConvertStringToType(element.GetRawText(), targetType, out converted))
                    return true;

                error = $"Can't convert JSON {element.ValueKind} to {targetType.Name}";
                return false;
            }

            if (targetType.IsEnum)
            {
                if (value is string text && TryConvertStringToType(text, targetType, out converted))
                    return true;
                if (value is IConvertible)
                {
                    try
                    {
                        converted = Enum.ToObject(targetType, Convert.ToInt64(value, CultureInfo.InvariantCulture));
                        return true;
                    }
                    catch
                    {
                    }
                }
            }

            if (targetType == typeof(GameObject))
            {
                if (value is Transform transform)
                {
                    converted = transform.gameObject;
                    return true;
                }
                if (value is Component component)
                {
                    converted = component.gameObject;
                    return true;
                }
            }

            if (targetType == typeof(Transform))
            {
                if (value is GameObject gameObject)
                {
                    converted = gameObject.transform;
                    return true;
                }
                if (value is Component component)
                {
                    converted = component.transform;
                    return true;
                }
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(targetType))
            {
                var casted = TryCastIl2CppObject(value, targetType);
                if (casted != null)
                {
                    converted = casted;
                    return true;
                }

                GameObject? owner = value switch
                {
                    GameObject go => go,
                    Transform transform => transform.gameObject,
                    Component component => component.gameObject,
                    _ => null
                };

                if (owner != null)
                {
                    if (value is Component existing && targetType.IsInstanceOfType(existing))
                    {
                        converted = existing;
                        return true;
                    }

                    var component = TryGetComponentByType(owner, targetType);
                    if (component != null && targetType.IsInstanceOfType(component))
                    {
                        converted = component;
                        return true;
                    }
                }
            }

            if (targetType == typeof(string))
            {
                if (value is IFormattable formattable)
                {
                    converted = formattable.ToString(null, CultureInfo.InvariantCulture);
                    return true;
                }
                converted = value.ToString();
                return true;
            }

            if (targetType.IsPrimitive || targetType == typeof(decimal))
            {
                if (value is string text && TryConvertStringToType(text, targetType, out converted))
                    return true;
                try
                {
                    converted = Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
                    return true;
                }
                catch
                {
                }
            }

            error = $"Can't convert {value.GetType().Name} to {targetType.Name}";
            return false;
        }

        private static bool TryConvertStringToType(string text, Type targetType, out object? converted)
        {
            converted = null;
            var type = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (type == typeof(string))
            {
                converted = text;
                return true;
            }

            if (type == typeof(bool))
            {
                if (bool.TryParse(text, out var boolean))
                {
                    converted = boolean;
                    return true;
                }
                return false;
            }

            if (type == typeof(char))
            {
                if (text.Length == 1)
                {
                    converted = text[0];
                    return true;
                }
                return false;
            }

            if (type == typeof(Guid))
            {
                if (Guid.TryParse(text, out var guid))
                {
                    converted = guid;
                    return true;
                }
                return false;
            }

            if (type.IsEnum)
            {
                if (Enum.TryParse(type, text, true, out var enumValue) && enumValue != null)
                {
                    converted = enumValue;
                    return true;
                }
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric))
                {
                    try
                    {
                        converted = Enum.ToObject(type, numeric);
                        return true;
                    }
                    catch
                    {
                    }
                }
                return false;
            }

            if (IsNumericType(type))
            {
                try
                {
                    converted = Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        private static bool IsNumericType(Type type)
        {
            return type == typeof(sbyte) || type == typeof(byte) ||
                   type == typeof(short) || type == typeof(ushort) ||
                   type == typeof(int) || type == typeof(uint) ||
                   type == typeof(long) || type == typeof(ulong) ||
                   type == typeof(float) || type == typeof(double) ||
                   type == typeof(decimal);
        }

        private static bool IsUnsafeType(Type type)
        {
            return typeof(Type).IsAssignableFrom(type) ||
                   typeof(MemberInfo).IsAssignableFrom(type) ||
                   typeof(Assembly).IsAssignableFrom(type) ||
                   typeof(Delegate).IsAssignableFrom(type) ||
                   typeof(Stream).IsAssignableFrom(type);
        }

        private static bool JsonEquals(JsonElement left, JsonElement right)
        {
            if (left.ValueKind == JsonValueKind.Number && right.ValueKind == JsonValueKind.Number)
            {
                return left.TryGetDouble(out var leftNumber) && right.TryGetDouble(out var rightNumber) &&
                    leftNumber == rightNumber;
            }

            if (left.ValueKind != right.ValueKind) return false;

            switch (left.ValueKind)
            {
                case JsonValueKind.String:
                    return string.Equals(left.GetString(), right.GetString(), StringComparison.Ordinal);
                case JsonValueKind.True:
                case JsonValueKind.False:
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return true;
                case JsonValueKind.Array:
                {
                    if (left.GetArrayLength() != right.GetArrayLength()) return false;
                    using var leftEnumerator = left.EnumerateArray();
                    using var rightEnumerator = right.EnumerateArray();
                    while (leftEnumerator.MoveNext() && rightEnumerator.MoveNext())
                    {
                        if (!JsonEquals(leftEnumerator.Current, rightEnumerator.Current)) return false;
                    }
                    return true;
                }
                case JsonValueKind.Object:
                {
                    var leftCount = 0;
                    var rightCount = 0;
                    foreach (var property in left.EnumerateObject())
                    {
                        leftCount++;
                        if (!TryGetProperty(right, property.Name, out var rightProperty)) return false;
                        if (!JsonEquals(property.Value, rightProperty)) return false;
                    }
                    foreach (var _ in right.EnumerateObject()) rightCount++;
                    return leftCount == rightCount;
                }
                default:
                    return left.GetRawText() == right.GetRawText();
            }
        }
    }
}
