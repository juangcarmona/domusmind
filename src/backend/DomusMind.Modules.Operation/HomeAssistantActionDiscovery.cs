using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeAssistantReadTransport
{
    internal static IReadOnlyList<HomeDeviceAction> ReadDiscoveredServices(JsonElement catalogue, JsonElement entity, string? unit)
    {
        if (catalogue.ValueKind != JsonValueKind.Array || catalogue.GetArrayLength() > MaxCatalogueEntities) return [];
        var domains = catalogue.EnumerateArray().Where(item => ReadString(item, "domain") == ClimateDomain).ToArray();
        if (domains.Length != 1 || ObjectProperty(domains[0], "services") is not { ValueKind: JsonValueKind.Object } services)
            return [];

        var attributes = ObjectProperty(entity, "attributes");
        var discovered = new Dictionary<string, HomeDeviceAction>(StringComparer.Ordinal);
        foreach (var service in services.EnumerateObject())
        {
            var name = $"{ClimateDomain}.{service.Name}";
            if (!IsEntityId(name) || !TargetsClimateOnly(service.Value, attributes)) continue;

            var fields = ObjectProperty(service.Value, "fields");
            var inputs = new Dictionary<string, HomeActionInput>(StringComparer.Ordinal);
            if (fields.ValueKind == JsonValueKind.Object && !ReadInputs(fields, attributes, unit, inputs)) continue;
            if (!discovered.TryAdd(name, new(name, inputs, unit is "°C" or "°F" ? unit : null))) return [];
        }
        return discovered.Values.OrderBy(action => action.Operation, StringComparer.Ordinal).Take(32).ToArray();
    }

    private static bool TargetsClimateOnly(JsonElement service, JsonElement attributes)
    {
        var target = ObjectProperty(service, "target");
        if (target.ValueKind != JsonValueKind.Object || target.EnumerateObject().Any(item => item.Name != "entity"))
            return false;

        var selectors = Property(target, "entity");
        if (selectors.ValueKind == JsonValueKind.Object)
            return ExactClimateDomain(selectors) && Applies(selectors, attributes);
        if (selectors.ValueKind != JsonValueKind.Array || selectors.GetArrayLength() is 0 or > 16)
            return false;
        return selectors.EnumerateArray().All(ExactClimateDomain) && selectors.EnumerateArray().Any(item => Applies(item, attributes));
    }

    private static bool ExactClimateDomain(JsonElement selector)
    {
        if (selector.ValueKind != JsonValueKind.Object ||
            selector.EnumerateObject().Any(item => item.Name is not ("domain" or "supported_features")))
            return false;
        var domain = Property(selector, "domain");
        return domain.ValueKind == JsonValueKind.String && domain.GetString() == ClimateDomain ||
            domain.ValueKind == JsonValueKind.Array && domain.GetArrayLength() == 1 &&
            domain[0].ValueKind == JsonValueKind.String && domain[0].GetString() == ClimateDomain;
    }

    private static bool Applies(JsonElement selector, JsonElement attributes)
    {
        var required = Property(selector, "supported_features");
        if (required.ValueKind == JsonValueKind.Undefined) return true;
        var actual = Property(attributes, "supported_features");
        return required.ValueKind == JsonValueKind.Array && actual.ValueKind == JsonValueKind.Number &&
            actual.TryGetInt64(out var features) && required.EnumerateArray().Any(flag =>
                flag.ValueKind == JsonValueKind.Number && flag.TryGetInt64(out var value) && value > 0 && (features & value) == value);
    }

    private static bool ReadInputs(JsonElement fields, JsonElement attributes, string? unit, Dictionary<string, HomeActionInput> inputs)
    {
        foreach (var field in fields.EnumerateObject())
        {
            var required = Property(field.Value, "required").ValueKind == JsonValueKind.True;
            var filter = ObjectProperty(field.Value, "filter");
            var selector = ObjectProperty(field.Value, "selector");
            var knownFilter = filter.ValueKind != JsonValueKind.Object ||
                filter.EnumerateObject().All(item => item.Name == "supported_features");
            var input = IsActionField(field.Name) && knownFilter && Applies(filter, attributes) &&
                (field.Name != "temperature" || unit is "°C" or "°F")
                ? DescribeInput(field.Name, selector, attributes, required) : null;
            if (input is null)
            {
                // Optional provider fields outside the supported scalar contract are never forwarded.
                if (required) return false;
                continue;
            }
            if (!inputs.TryAdd(field.Name, input) || inputs.Count > 10) return false;
        }
        return true;
    }

    private static HomeActionInput? DescribeInput(string name, JsonElement selector, JsonElement attributes, bool required)
    {
        var state = ObjectProperty(selector, "state");
        var advertised = ObjectProperty(selector, "select");
        if (state.ValueKind == JsonValueKind.Object || advertised.ValueKind == JsonValueKind.Object)
        {
            var deviceChoices = ReadChoices(Property(attributes, name + "s"));
            if (advertised.ValueKind == JsonValueKind.Undefined)
                return deviceChoices.Length == 0 ? null : new("choice", Choices: deviceChoices, Required: required);
            if (Property(advertised, "multiple").ValueKind == JsonValueKind.True ||
                Property(advertised, "custom_value").ValueKind == JsonValueKind.True)
                return null;
            var options = ReadChoices(Property(advertised, "options"));
            if (name == "hvac_mode" || deviceChoices.Length > 0)
                options = [.. options.Intersect(deviceChoices, StringComparer.Ordinal)];
            return options.Length == 0 ? null : new("choice", Choices: options, Required: required);
        }

        if (Property(selector, "boolean").ValueKind is JsonValueKind.Null or JsonValueKind.Object)
            return new("boolean", Required: required);

        var number = ObjectProperty(selector, "number");
        if (DecimalProperty(number, "min") is not { } min || DecimalProperty(number, "max") is not { } max || min > max)
            return null;
        if (name == "temperature")
        {
            if (DecimalProperty(attributes, "min_temp") is not { } deviceMin ||
                DecimalProperty(attributes, "max_temp") is not { } deviceMax)
                return null;
            min = Math.Max(min, deviceMin);
            max = Math.Min(max, deviceMax);
        }
        return min <= max ? new("number", min, max, Required: required) : null;
    }

    private static string[] ReadChoices(JsonElement list)
    {
        if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is 0 or > 32) return [];
        var values = list.EnumerateArray().Select(item =>
            item.ValueKind == JsonValueKind.String ? item.GetString() : ReadString(item, "value")).ToArray();
        return values.All(IsChoice) ? [.. values.Select(value => value!).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)] : [];
    }

    private static bool IsChoice(string? value) => value is { Length: > 0 and <= 48 } &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or ' ');

    private static bool IsActionField(string key) => key is { Length: > 0 and <= 40 } &&
        key is not ("entity_id" or "device_id" or "area_id" or "floor_id" or "label_id" or "target" or "service" or "domain") &&
        key.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '_');

    private static decimal? DecimalProperty(JsonElement element, string key) =>
        Property(element, key) is { ValueKind: JsonValueKind.Number } number && number.TryGetDecimal(out var value) ? value : null;

    private static JsonElement Property(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value) ? value : default;

    private static JsonElement ObjectProperty(JsonElement element, string key) =>
        Property(element, key) is { ValueKind: JsonValueKind.Object } value ? value : default;
}
