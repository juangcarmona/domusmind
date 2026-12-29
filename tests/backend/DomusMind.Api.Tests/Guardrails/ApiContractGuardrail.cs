using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>
/// The API contract as one readable file, architecture/api-contract.txt: operations, bodies, responses and fields. A change to it is
/// seen in review. Run the test with GUARDRAILS_UPDATE_CONTRACT=1 to write an intended change.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed partial class ApiContractGuardrail(ComposedApp app)
{
    internal const string Rule = "undeclared-response";
    internal const string HiddenRule = "hidden-from-contract";

    private static string ContractPath => Path.Combine(RepositoryRoot.Path, "architecture", "api-contract.txt");

    internal static OpenApiDocument Document(ComposedApp app)
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
    }

    [Fact]
    public void The_contract_matches_the_versioned_reference()
    {
        var contract = Describe(Document(app));
        contract.Split('\n').Length.Should().BeGreaterThan(500, "an empty document would prove nothing");
        if (Environment.GetEnvironmentVariable("GUARDRAILS_UPDATE_CONTRACT") == "1") File.WriteAllText(ContractPath, contract);

        VerifyReference(contract, File.ReadAllText(ContractPath).ReplaceLineEndings("\n"));
    }

    internal static void VerifyReference(string contract, string expected)
    {
        var before = expected.Split('\n');
        var now = contract.Split('\n');
        now.Except(before).Should().BeEmpty("the API contract gained these lines; if intended, update architecture/api-contract.txt");
        before.Except(now).Should().BeEmpty("the API contract lost these lines; if intended, update architecture/api-contract.txt");
        contract.Should().Be(expected);
    }

    [Fact]
    public void Every_operation_declares_its_responses() =>
        KnownViolations.Verify(Rule, WithoutDeclaredResponses(Document(app)));

    /// <summary>An endpoint left out of the document would escape both checks above.</summary>
    [Fact]
    public void Every_api_endpoint_is_in_the_contract()
    {
        var document = Document(app);

        KnownViolations.Verify(HiddenRule, app.Endpoints.Where(endpoint => EndpointName.Of(endpoint).Contains(" /api/", StringComparison.Ordinal) && OperationOf(document, endpoint) is null).Select(EndpointName.Of));
    }

    internal static OpenApiOperation? OperationOf(OpenApiDocument document, RouteEndpoint endpoint)
    {
        var parts = EndpointName.Of(endpoint).Split(' ', 2);
        var path = Constraint().Replace(parts[1], "}");
        return document.Paths.FirstOrDefault(item => string.Equals(item.Key, path, StringComparison.OrdinalIgnoreCase)).Value?.Operations
            .FirstOrDefault(item => string.Equals(item.Key.ToString(), parts[0], StringComparison.OrdinalIgnoreCase)).Value;
    }

    [GeneratedRegex(@":[^}/]+\}")]
    private static partial Regex Constraint();

    /// <summary>An operation says what it answers when it succeeds: a typed result, or a status that has none.</summary>
    internal static IEnumerable<string> WithoutDeclaredResponses(OpenApiDocument document) =>
        from path in document.Paths
        from operation in path.Value.Operations
        where !operation.Value.Responses.Any(response => response.Key.StartsWith('2') && (response.Key != "200" || response.Value.Content.Count > 0))
        select $"{operation.Key.ToString().ToUpperInvariant()} {path.Key}";

    internal static string Describe(OpenApiDocument document)
    {
        var text = new StringBuilder();
        foreach (var (path, item) in document.Paths.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            foreach (var (verb, operation) in item.Operations.OrderBy(pair => pair.Key))
            {
                var name = $"{verb.ToString().ToUpperInvariant()} {path}";
                foreach (var parameter in operation.Parameters.OrderBy(parameter => parameter.Name, StringComparer.Ordinal))
                    text.Append($"{name} {parameter.In?.ToString().ToLowerInvariant()} {parameter.Name}{(parameter.Required ? "" : "?")}: {TypeOf(parameter.Schema)}\n");
                foreach (var (media, content) in operation.RequestBody?.Content ?? new Dictionary<string, OpenApiMediaType>())
                    text.Append($"{name} body {media}: {TypeOf(content.Schema)}\n");
                foreach (var (status, response) in operation.Responses.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    text.Append($"{name} -> {status}: {string.Join(" or ", response.Content.Select(content => TypeOf(content.Value.Schema)).Distinct())}".TrimEnd() + "\n");
            }

        foreach (var (name, schema) in document.Components.Schemas.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (schema.Enum.Count > 0) text.Append($"{name}: {TypeOf(schema)}\n");
            foreach (var (field, type) in schema.Properties.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                text.Append($"{name}.{field}{(type.Nullable ? "?" : "")}: {TypeOf(type)}{(schema.Required.Contains(field) ? " required" : "")}{Limits(type)}\n");
        }

        return text.ToString();
    }

    private static string Limits(OpenApiSchema schema) => string.Concat(
        schema.MinLength is { } shortest ? $" min length {shortest}" : "", schema.MaxLength is { } longest ? $" max length {longest}" : "",
        schema.Minimum is { } least ? $" min {least}" : "", schema.Maximum is { } most ? $" max {most}" : "", schema.Pattern is { } pattern ? $" matches {pattern}" : "");

    private static string? ValueOf(IOpenApiAny value) => value switch
    {
        OpenApiString text => text.Value,
        OpenApiInteger number => number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    private static string TypeOf(OpenApiSchema? schema)
    {
        if (schema is null) return "none";
        if (schema.Reference is { } reference) return reference.Id;
        if (schema.AllOf.Count > 0) return string.Join(" & ", schema.AllOf.Select(TypeOf));
        if (schema.OneOf.Count > 0) return string.Join(" | ", schema.OneOf.Select(TypeOf));
        if (schema.Type == "array") return TypeOf(schema.Items) + "[]";
        if (schema.AdditionalProperties is { } value) return $"map of {TypeOf(value)}";
        var type = schema.Format is null ? schema.Type ?? "any" : $"{schema.Type}({schema.Format})";
        return schema.Enum.Count == 0 ? type : $"{type} of {string.Join(", ", schema.Enum.Select(ValueOf))}";
    }
}
