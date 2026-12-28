using System.Text;
using FluentAssertions;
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
public sealed class ApiContractGuardrail(ComposedApp app)
{
    internal const string Rule = "undeclared-response";

    private static string ContractPath => Path.Combine(RepositoryRoot.Path, "architecture", "api-contract.txt");

    private OpenApiDocument Document()
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
    }

    [Fact]
    public void The_contract_matches_the_versioned_reference()
    {
        var contract = Describe(Document());
        contract.Split('\n').Length.Should().BeGreaterThan(500, "an empty document would prove nothing");
        if (Environment.GetEnvironmentVariable("GUARDRAILS_UPDATE_CONTRACT") == "1") File.WriteAllText(ContractPath, contract);

        var expected = File.ReadAllText(ContractPath).ReplaceLineEndings("\n");
        var before = expected.Split('\n');
        var now = contract.Split('\n');
        now.Except(before).Should().BeEmpty("the API contract gained these lines; if intended, update architecture/api-contract.txt");
        before.Except(now).Should().BeEmpty("the API contract lost these lines; if intended, update architecture/api-contract.txt");
        contract.Should().Be(expected);
    }

    [Fact]
    public void Every_operation_declares_its_responses() =>
        KnownViolations.Verify(Rule, WithoutDeclaredResponses(Document()));

    /// <summary>An operation that declares nothing appears as a single 200 without content, which tells a client nothing.</summary>
    internal static IEnumerable<string> WithoutDeclaredResponses(OpenApiDocument document) =>
        from path in document.Paths
        from operation in path.Value.Operations
        where operation.Value.Responses.Count == 0
              || operation.Value.Responses.Count == 1 && operation.Value.Responses.TryGetValue("200", out var only) && only.Content.Count == 0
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
                text.Append($"{name}.{field}{(type.Nullable ? "?" : "")}: {TypeOf(type)}\n");
        }

        return text.ToString();
    }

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
