using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

internal static class HomeActionArguments
{
    internal static Dictionary<string, JsonElement>? Validate(HomeDeviceAction action, JsonElement arguments, bool useMaximumIfLower)
    {
        if (arguments.ValueKind != JsonValueKind.Object || arguments.GetRawText().Length > 4096)
            return null;

        var validated = new SortedDictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var argument in arguments.EnumerateObject())
        {
            if (!action.Inputs.TryGetValue(argument.Name, out var input) ||
                Normalize(argument.Value, input, useMaximumIfLower && argument.Name == "temperature") is not { } value ||
                !validated.TryAdd(argument.Name, value))
                return null;
        }
        if (action.Inputs.Any(input => input.Value.Required && !validated.ContainsKey(input.Key)))
            return null;
        return new(validated, StringComparer.Ordinal);
    }

    private static JsonElement? Normalize(JsonElement value, HomeActionInput input, bool useMaximumIfLower)
    {
        if (input.Type == "boolean" && value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return value;
        if (input.Type == "choice" && value.ValueKind == JsonValueKind.String &&
            input.Choices?.Contains(value.GetString(), StringComparer.Ordinal) == true)
            return value;
        if (input.Type != "number" || value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var number) ||
            input.Minimum is not { } minimum || input.Maximum is not { } maximum || number < minimum)
            return null;

        if (number <= maximum) return JsonSerializer.SerializeToElement(number);
        return useMaximumIfLower ? JsonSerializer.SerializeToElement(maximum) : null;
    }

    internal static string Definition(HomeDeviceAction action) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { action.Operation, action.Unit, Inputs = action.Inputs.OrderBy(input => input.Key, StringComparer.Ordinal) })));
}
