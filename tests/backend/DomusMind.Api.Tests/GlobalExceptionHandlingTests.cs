using System.Net;
using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Tests.Shared;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.Api.Tests;

/// <summary>
/// End-to-end marker test for ADR-0024 and ADR-0025 over HTTP: request text that reaches an exception message must
/// appear in no log entry, including the ASP.NET exception middleware, and in no response body.
/// </summary>
public sealed class GlobalExceptionHandlingTests
{
    private const string Marker = "MARKER-7f3a-household-secret";

    private sealed record ProbeCommand(string Text) : ICommand<string>;

    private sealed class ThrowingHandler : ICommandHandler<ProbeCommand, string>
    {
        public Task<string> Handle(ProbeCommand command, CancellationToken cancellationToken)
            => throw new InvalidOperationException($"failed on {command.Text}");
    }

    private sealed class RejectingValidator : IValidator<ProbeCommand>
    {
        public Task<ValidationResult> Validate(ProbeCommand instance, CancellationToken cancellationToken)
            => Task.FromResult(instance.Text.StartsWith("invalid", StringComparison.Ordinal)
                ? ValidationResult.Failure("text_invalid")
                : ValidationResult.Success());
    }

    private static async Task<(HttpResponseMessage Response, string Body, CapturingLoggerProvider Logs)> Post(string text)
    {
        var logs = new CapturingLoggerProvider();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Trace).AddProvider(logs);
        builder.Services.AddTransient<ICommandHandler<ProbeCommand, string>, ThrowingHandler>();
        builder.Services.AddTransient<IValidator<ProbeCommand>, RejectingValidator>();
        await using var app = builder.Build();
        app.UseDomusMindExceptionHandler();
        app.MapPost("/probe", (Delegate)((HttpContext context) =>
            new CommandDispatcher(context.RequestServices).Dispatch(new ProbeCommand(text))));
        await app.StartAsync();

        using var client = app.GetTestClient();
        var response = await client.PostAsync("/probe", null);
        return (response, await response.Content.ReadAsStringAsync(), logs);
    }

    [Fact]
    public async Task A_handler_exception_carrying_request_text_reaches_no_log_and_no_response()
    {
        var (response, body, logs) = await Post($"throw-{Marker}");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        logs.Entries.Should().Contain(e => e.Level == LogLevel.Error, "the unhandled exception is still logged");
        logs.AllText().Should().NotContain(Marker);
        body.Should().NotContain(Marker);
    }

    [Fact]
    public async Task A_validation_failure_maps_to_400_without_an_error_entry_and_without_the_text()
    {
        var (response, body, logs) = await Post($"invalid-{Marker}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetProperty("code").GetString().Should().Be("validation_failed");
        doc.RootElement.GetProperty("errors").EnumerateArray().Select(e => e.GetString()).Should().Equal("text_invalid");
        logs.Entries.Should().NotContain(e => e.Level >= LogLevel.Error, "an expected client error is not an unhandled exception");
        logs.AllText().Should().NotContain(Marker);
        body.Should().NotContain(Marker);
    }
}
