using System.Text.Json;
using System.Text.RegularExpressions;

namespace CustomizeLib.BepInEx.Internal.Components.ScriptSkin
{
    internal static class InstructionArgs
    {
        private static Regex PlaceholderRegex { get; } =
            new(@"\$\$|\$args(?![A-Za-z0-9_])|\$(\d+)|\$([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.Compiled);

        internal static JsonElement? Resolve(JsonElement? template, JsonElement? args, IReadOnlyList<string>? parameters = null)
        {
            if (template is not { } value) return null;
            if (args is not { } argValue || argValue.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                return value;

            return ResolveElement(value, argValue, parameters ?? []);
        }

        private static JsonElement ResolveElement(JsonElement template, JsonElement args, IReadOnlyList<string> parameters)
        {
            switch (template.ValueKind)
            {
                case JsonValueKind.Object:
                {
                    using var stream = new MemoryStream();
                    using (var writer = new Utf8JsonWriter(stream))
                    {
                        writer.WriteStartObject();
                        foreach (var property in template.EnumerateObject())
                        {
                            writer.WritePropertyName(ResolveString(property.Name, args, parameters));
                            WriteResolved(writer, property.Value, args, parameters);
                        }
                        writer.WriteEndObject();
                    }

                    using var document = JsonDocument.Parse(stream.ToArray());
                    return document.RootElement.Clone();
                }
                case JsonValueKind.Array:
                {
                    using var stream = new MemoryStream();
                    using (var writer = new Utf8JsonWriter(stream))
                    {
                        writer.WriteStartArray();
                        foreach (var item in template.EnumerateArray())
                            WriteResolved(writer, item, args, parameters);
                        writer.WriteEndArray();
                    }

                    using var document = JsonDocument.Parse(stream.ToArray());
                    return document.RootElement.Clone();
                }
                case JsonValueKind.String:
                    return ResolveStringElement(template.GetString() ?? "", args, parameters);
                default:
                    return template.Clone();
            }
        }

        private static void WriteResolved(Utf8JsonWriter writer, JsonElement element, JsonElement args,
            IReadOnlyList<string> parameters)
        {
            if (element.ValueKind == JsonValueKind.String)
            {
                ResolveStringElement(element.GetString() ?? "", args, parameters).WriteTo(writer);
                return;
            }

            ResolveElement(element, args, parameters).WriteTo(writer);
        }

        private static JsonElement ResolveStringElement(string text, JsonElement args, IReadOnlyList<string> parameters)
        {
            if (text == "$args")
                return args.Clone();

            if (TryGetSinglePlaceholder(text, out var index, out var name))
            {
                var found = name != null
                    ? TryGetNamedArgument(args, parameters, name, out var value)
                    : TryGetArgument(args, index, out value);
                if (found) return value.Clone();

                LogMissingArgument(name ?? index.ToString());
                return JsonSerializer.SerializeToElement(text);
            }

            return JsonSerializer.SerializeToElement(ResolveString(text, args, parameters));
        }

        private static string ResolveString(string text, JsonElement args, IReadOnlyList<string> parameters)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains('$')) return text;

            return PlaceholderRegex.Replace(text, match =>
            {
                var token = match.Value;
                if (token == "$$") return "$";
                if (token == "$args") return args.GetRawText();

                if (match.Groups[1].Success && int.TryParse(match.Groups[1].Value, out var index))
                {
                    if (TryGetArgument(args, index, out var value))
                        return ToStringValue(value);

                    LogMissingArgument(index.ToString());
                }
                else if (match.Groups[2].Success)
                {
                    var name = match.Groups[2].Value;
                    if (TryGetNamedArgument(args, parameters, name, out var value))
                        return ToStringValue(value);

                    LogMissingArgument(name);
                }

                return token;
            });
        }

        private static string ToStringValue(JsonElement value) =>
            value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : value.GetRawText();

        private static bool TryGetSinglePlaceholder(string text, out int index, out string? name)
        {
            index = -1;
            name = null;
            if (text.Length < 2 || text[0] != '$') return false;

            if (!char.IsDigit(text[1]))
            {
                if (!IsIdentifierStart(text[1])) return false;
                for (var i = 2; i < text.Length; i++)
                    if (!IsIdentifierPart(text[i])) return false;
                if (text == "$args") return false;
                name = text[1..];
                return true;
            }

            for (var i = 1; i < text.Length; i++)
                if (!char.IsDigit(text[i])) return false;

            return int.TryParse(text.AsSpan(1), out index) && index >= 0;
        }

        private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';
        private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';

        private static bool TryGetNamedArgument(JsonElement args, IReadOnlyList<string> parameters, string name,
            out JsonElement value)
        {
            if (args.ValueKind == JsonValueKind.Object)
            {
                if (args.TryGetProperty(name, out value)) return true;
                foreach (var property in args.EnumerateObject())
                {
                    if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        value = property.Value;
                        return true;
                    }
                }
            }

            for (var i = 0; i < parameters.Count; i++)
            {
                if (!string.Equals(parameters[i], name, StringComparison.OrdinalIgnoreCase)) continue;
                return TryGetArgument(args, i, out value);
            }

            value = default;
            return false;
        }

        private static bool TryGetArgument(JsonElement args, int index, out JsonElement value)
        {
            if (args.ValueKind == JsonValueKind.Array)
            {
                if (index < args.GetArrayLength())
                {
                    value = args[index];
                    return true;
                }
            }
            else if (args.ValueKind == JsonValueKind.Object)
            {
                if (args.TryGetProperty(index.ToString(), out value))
                    return true;
            }
            else if (index == 0)
            {
                value = args;
                return true;
            }

            value = default;
            return false;
        }

        private static void LogMissingArgument(string token) =>
            Logger.LogWarning($"Can't find the argument ${token} in the passed arguments");
    }
}
