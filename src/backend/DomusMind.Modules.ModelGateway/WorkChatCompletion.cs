using System.Diagnostics;
using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.ModelGateway.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.ModelGateway;

/// <summary>Shared accounted flow for the work-token route and the node's derived execution boundary.</summary>
internal sealed class WorkChatCompletion(
    IWorkLeases leases,
    IWorkModelCalls calls,
    EndpointSelection selection,
    UpstreamModelClient upstream,
    ModelGatewayDbContext db,
    TimeProvider clock) : IWorkChatCompletion
{
    internal async Task<GatewayResult> CompleteAsync(WorkTokenSubject? work, JsonObject request, CancellationToken cancellationToken)
    {
        if (ChatCompletionInput.Errors(request).Length != 0) return GatewayResult.Refusal(StatusCodes.Status400BadRequest, "invalid_request", "Invalid chat completion request.");
        if (work is not { } subject) return GatewayResult.Refusal(StatusCodes.Status403Forbidden, "forbidden", "The token names no work item.");
        if (!await leases.IsCurrentAsync(subject.ItemId, subject.Generation, cancellationToken)) return GatewayResult.StaleLease();

        var model = request["model"]!.GetValue<string>();
        var started = Stopwatch.GetTimestamp();

        // The routing was decided when the request was created and is read from the root, never from the host. An
        // unreadable routing is a stale claim, so no model is called.
        if (await calls.RoutingOfAsync(subject.ItemId, subject.Generation, cancellationToken) is not { } routing) return GatewayResult.StaleLease();
        if (selection.Select(model, routing) is not { } endpoint)
        {
            await RecordAsync(subject, null, model, ModelCallStatuses.NoAllowedEndpoint, null, started, cancellationToken);
            return GatewayResult.NoAllowedEndpoint();
        }

        // One conditional UPDATE admits the call or refuses it before any model is reached. No endpoint means no charge.
        if (!await calls.TryChargeCallAsync(subject.ItemId, subject.Generation, cancellationToken))
        {
            await RecordAsync(subject, null, model, ModelCallStatuses.BudgetExhausted, null, started, cancellationToken);
            return GatewayResult.BudgetExhausted();
        }

        UpstreamResult result;
        try
        {
            result = await upstream.CompleteAsync(endpoint, request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The attempt was charged before dispatch. Preserve its receipt, with unknown usage, even if its caller disconnects.
            await RecordAsync(subject, endpoint, model, ModelCallStatuses.Cancelled, null, started, CancellationToken.None);
            throw;
        }
        await calls.RecordTokensAsync(subject.ItemId, (result.PromptTokens ?? 0) + (result.CompletionTokens ?? 0), CancellationToken.None);
        var answered = result.Outcome == UpstreamOutcome.Answered;
        var status = answered ? ModelCallStatuses.Ok : ModelCallStatuses.ModelUnavailable;
        await RecordAsync(subject, endpoint, model, status, result, started, CancellationToken.None);

        // The upstream call may have finished after the requester revoked its lease.
        if (!await leases.IsCurrentAsync(subject.ItemId, subject.Generation, cancellationToken))
            return GatewayResult.StaleLease();
        if (answered) return GatewayResult.Answer(result.Body!, endpoint);

        return result.Outcome == UpstreamOutcome.TimedOut
            ? GatewayResult.Unavailable(StatusCodes.Status504GatewayTimeout, "The model endpoint did not answer in time.")
            : GatewayResult.Unavailable(StatusCodes.Status502BadGateway, "The model endpoint refused or failed the call.");
    }

    private async Task RecordAsync(
        WorkTokenSubject subject, ModelEndpointOptions? endpoint, string model, string status,
        UpstreamResult? result, long started, CancellationToken cancellationToken)
    {
        db.ModelCalls.Add(new ModelCall
        {
            Id = Guid.NewGuid(),
            ItemId = subject.ItemId,
            Generation = subject.Generation,
            EndpointName = endpoint?.Name,
            EndpointKind = endpoint?.Kind.ToString(),
            IsStub = endpoint?.IsStub ?? false,
            Model = model.Length > 200 ? model[..200] : model,
            Status = status,
            UpstreamStatus = result?.StatusCode,
            DurationMs = (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            PromptTokens = result?.PromptTokens,
            CompletionTokens = result?.CompletionTokens,
            CreatedAt = clock.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    async Task<WorkChatCompletionResponse> IWorkChatCompletion.CompleteAsync(Guid workId, int generation, JsonObject body, CancellationToken ct)
    {
        var result = await CompleteAsync(new(workId, generation), body, ct);
        return new(result.StatusCode, result.Body, result.EndpointName, result.AnsweredBy);
    }
}
