using DomusMind.Application.Abstractions.Validation;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Tests.Shared;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Messaging;

public sealed class DecoratorChainTests
{
    private static CapturedLog Completion(DispatchChainHarness h) => h.Logs.Entries.Single(e => e.State.ContainsKey("Outcome"));

    // Validation (2.4)

    [Fact]
    public async Task Command_without_validators_passes_through_to_the_handler()
    {
        var h = new DispatchChainHarness();
        var result = await h.Commands(h.Build()).Dispatch(new ProbeCommand("x"));

        result.Should().Be("ok");
        h.Trace.Steps.Should().Contain("handler");
    }

    [Fact]
    public async Task Invalid_command_never_reaches_its_handler()
    {
        var h = new DispatchChainHarness();
        h.Services.AddTransient<IValidator<ProbeCommand>>(_ => new RejectingValidator<ProbeCommand>(h.Trace, "text_required"));

        var act = () => h.Commands(h.Build()).Dispatch(new ProbeCommand("x"));

        (await act.Should().ThrowAsync<RequestValidationException>())
            .Which.Errors.Should().Equal("text_required");
        h.Trace.Steps.Should().NotContain("handler");
    }

    [Fact]
    public async Task All_validator_errors_are_reported_together()
    {
        var h = new DispatchChainHarness();
        h.Services.AddTransient<IValidator<ProbeCommand>>(_ => new RejectingValidator<ProbeCommand>(h.Trace, "a_required", "b_too_long"));
        h.Services.AddTransient<IValidator<ProbeCommand>>(_ => new RejectingValidator<ProbeCommand>(h.Trace, "c_invalid"));

        var act = () => h.Commands(h.Build()).Dispatch(new ProbeCommand("x"));

        (await act.Should().ThrowAsync<RequestValidationException>())
            .Which.Errors.Should().BeEquivalentTo("a_required", "b_too_long", "c_invalid");
    }

    [Fact]
    public async Task Invalid_query_never_reaches_its_handler_and_reports_all_errors()
    {
        var h = new DispatchChainHarness();
        h.Services.AddTransient<IValidator<ProbeQuery>>(_ => new RejectingValidator<ProbeQuery>(h.Trace, "a"));
        h.Services.AddTransient<IValidator<ProbeQuery>>(_ => new RejectingValidator<ProbeQuery>(h.Trace, "b"));

        var act = () => h.Queries(h.Build()).Dispatch(new ProbeQuery("x"));

        (await act.Should().ThrowAsync<RequestValidationException>())
            .Which.Errors.Should().BeEquivalentTo("a", "b");
        h.Trace.Steps.Should().NotContain("handler");
    }

    // Logging (3.3)

    [Fact]
    public async Task Success_is_logged_with_type_outcome_duration_and_correlation()
    {
        var h = new DispatchChainHarness();
        using var activity = new System.Diagnostics.Activity("probe").Start();

        await h.Commands(h.Build()).Dispatch(new ProbeCommand("x"));

        var log = Completion(h);
        log.State["RequestType"].Should().Be(nameof(ProbeCommand));
        log.State["Outcome"].Should().Be("success");
        log.State["ElapsedMilliseconds"].Should().BeOfType<long>();
        log.State["CorrelationId"].Should().Be(activity.TraceId.ToString());
    }

    [Fact]
    public async Task Validation_failure_is_logged_as_validation_failed()
    {
        var h = new DispatchChainHarness();
        h.Services.AddTransient<IValidator<ProbeCommand>>(_ => new RejectingValidator<ProbeCommand>(h.Trace, "e"));

        await FluentActions.Awaiting(() => h.Commands(h.Build()).Dispatch(new ProbeCommand("x")))
            .Should().ThrowAsync<RequestValidationException>();

        Completion(h).State["Outcome"].Should().Be("validation_failed");
    }

    [Fact]
    public async Task Handler_exception_is_logged_as_failed_by_type_name_only()
    {
        var h = new DispatchChainHarness();

        await FluentActions.Awaiting(() => h.Commands(h.Build()).Dispatch(new ProbeCommand("boom")))
            .Should().ThrowAsync<InvalidOperationException>();

        var log = Completion(h);
        log.State["Outcome"].Should().Be("failed");
        log.ExceptionText.Should().BeNull();
        h.Logs.AllText().Should().Contain(nameof(InvalidOperationException)).And.NotContain("secret household text");
    }

    [Fact]
    public async Task Query_success_and_failure_are_logged()
    {
        var h = new DispatchChainHarness();
        var queries = h.Queries(h.Build());

        await queries.Dispatch(new ProbeQuery("x"));
        await FluentActions.Awaiting(() => queries.Dispatch(new ProbeQuery("boom")))
            .Should().ThrowAsync<InvalidOperationException>();

        h.Logs.Entries.Where(e => e.State.ContainsKey("Outcome")).Select(e => e.State["Outcome"])
            .Should().Equal("success", "failed");
    }

    // Chain (4.3, 4.4, 4.5)

    [Fact]
    public async Task Order_is_validation_then_handler_then_the_logging_completion()
    {
        var h = new DispatchChainHarness();
        h.Services.AddTransient<IValidator<ProbeCommand>>(_ => new AcceptingValidator<ProbeCommand>(h.Trace));

        await h.Commands(h.Build()).Dispatch(new ProbeCommand("x"));

        h.Trace.Steps.Should().Equal("validation", "handler", "logging");
    }

    [Fact]
    public async Task Logging_wraps_a_missing_handler()
    {
        var h = new DispatchChainHarness(registerHandlers: false);

        await FluentActions.Awaiting(() => h.Commands(h.Build()).Dispatch(new ProbeCommand("x")))
            .Should().ThrowAsync<HandlerResolutionException>();

        Completion(h).State["Outcome"].Should().Be("failed");
    }

    [Fact]
    public async Task Authorization_stays_in_the_handler_and_a_denied_command_is_logged_as_failed()
    {
        var h = new DispatchChainHarness();

        await FluentActions.Awaiting(() => h.Commands(h.Build()).Dispatch(new ProbeCommand("deny")))
            .Should().ThrowAsync<DeniedException>();

        h.Trace.Steps.Should().Contain("handler");
        Completion(h).State["Outcome"].Should().Be("failed");
    }

    // Request names in logs (ADR-0026 one-file use cases nest Query and Command)

    private static class NamedUseCase
    {
        public sealed record Query;
    }

    [Fact]
    public void A_nested_request_is_logged_with_its_declaring_use_case()
    {
        RequestLogging.NameOf(typeof(NamedUseCase.Query)).Should().Be("DecoratorChainTests.NamedUseCase.Query");
        RequestLogging.NameOf(typeof(ProbeCommand)).Should().Be("ProbeCommand");
    }
}
