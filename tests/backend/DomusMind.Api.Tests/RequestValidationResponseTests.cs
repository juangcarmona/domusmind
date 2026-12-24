using System.Text.Json;
using DomusMind.Api;
using DomusMind.Application.Abstractions.Validation;
using FluentAssertions;

namespace DomusMind.Api.Tests;

public sealed class RequestValidationResponseTests
{
    [Fact]
    public void Body_carries_error_codes_and_trace_id_only()
    {
        var exception = new RequestValidationException(["list_name_required", "other_code"]);

        var json = JsonSerializer.Serialize(RequestValidationResponse.Create(exception, "trace-1"), JsonSerializerOptions.Web);

        using var doc = JsonDocument.Parse(json);
        doc.RootElement.EnumerateObject().Select(p => p.Name)
            .Should().BeEquivalentTo("code", "errors", "traceId");
        doc.RootElement.GetProperty("code").GetString().Should().Be("validation_failed");
        doc.RootElement.GetProperty("errors").EnumerateArray().Select(e => e.GetString())
            .Should().Equal("list_name_required", "other_code");
    }
}
