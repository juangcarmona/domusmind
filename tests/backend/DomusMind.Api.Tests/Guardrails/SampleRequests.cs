using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>
/// A plausible body for an operation, built from its schema, so that a request reaches the access check instead of failing before it.
/// When the values are not good enough for an endpoint, give it better ones in <see cref="Fields"/>.
/// </summary>
internal static class SampleRequests
{
    /// <summary>Values by field name, used wherever a field of that name appears.</summary>
    private static readonly Dictionary<string, string> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["color"] = "#3B82F6", ["email"] = "synthetic@example.test", ["time"] = "17:00", ["endTime"] = "18:00", ["date"] = "2027-03-10",
        ["endDate"] = "2027-03-10", ["role"] = "Adult", ["timeZoneId"] = "Europe/Madrid", ["weekStart"] = "2027-03-08", ["primaryLanguageCode"] = "en",
    };

    public static string Body(OpenApiDocument document, OpenApiOperation? operation, Guid household)
    {
        var schema = operation?.RequestBody?.Content.Values.FirstOrDefault()?.Schema;
        return (schema is null ? new JsonObject() : Value(document, "", schema, household, 0) ?? new JsonObject()).ToJsonString(JsonSerializerOptions.Default);
    }

    /// <summary>True when a household can be named in the path, the query or the body of the operation.</summary>
    public static bool NamesHousehold(OpenApiDocument document, OpenApiOperation operation) =>
        operation.Parameters.Any(parameter => IsHousehold(parameter.Name))
        || operation.RequestBody?.Content.Values.Any(content => Resolve(document, content.Schema).Properties.Keys.Any(IsHousehold)) == true;

    public static bool IsHousehold(string name) =>
        name.Equals("familyId", StringComparison.OrdinalIgnoreCase) || name.Equals("householdId", StringComparison.OrdinalIgnoreCase);

    private static JsonNode? Value(OpenApiDocument document, string name, OpenApiSchema reference, Guid household, int depth)
    {
        var schema = Resolve(document, reference);
        if (reference.Reference?.Id == nameof(DomusMind.Modules.Calendar.Contracts.CalendarSharingRequest))
            return new JsonObject { ["mode"] = "full" };
        if (IsHousehold(name)) return household.ToString();
        if (Fields.TryGetValue(name, out var known) && schema.Type == "string") return known;
        if (schema.Enum.FirstOrDefault() is { } first) return first is OpenApiString text ? text.Value : first is OpenApiInteger number ? number.Value : null;
        return schema.Type switch
        {
            "string" when schema.Format == "uuid" => Guid.NewGuid().ToString(),
            "string" when schema.Format == "date" => "2027-03-10",
            "string" when schema.Format == "date-time" => "2027-03-10T09:00:00Z",
            "string" when schema.Format == "time" => "17:00:00",
            "string" => "text",
            "integer" or "number" => 1,
            "boolean" => true,
            "array" when depth < 4 => new JsonArray(Value(document, "", schema.Items, household, depth + 1)),
            "array" => new JsonArray(),
            _ when depth < 4 => new JsonObject(schema.Properties.Select(property =>
                KeyValuePair.Create(property.Key, Value(document, property.Key, property.Value, household, depth + 1)))),
            _ => null,
        };
    }

    private static OpenApiSchema Resolve(OpenApiDocument document, OpenApiSchema schema)
    {
        if (schema.AllOf.Count == 1) schema = schema.AllOf[0];
        return schema.Reference is { } reference && document.Components.Schemas.TryGetValue(reference.Id, out var target) ? target : schema;
    }
}
