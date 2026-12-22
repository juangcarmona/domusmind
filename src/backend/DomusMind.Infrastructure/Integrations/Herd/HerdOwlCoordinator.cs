using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdOwlCoordinator(IHttpClientFactory clients, IOptions<HerdFamilyIntentOptions> options, TimeProvider time)
    : ITelegramOwlCoordinator
{
    internal const string Protocol = "herd-owl-context/1";
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<TelegramOwlTurn?> TurnAsync(TelegramOwlSubject subject, Guid turnId, string text, DateOnly? date,
        IReadOnlyList<string> allowedIntents, Guid? replyToReceiptId, TelegramOwlChoice? choice, CancellationToken ct)
    {
        var envelope = Envelope(subject, turnId);
        try
        {
            var response = await PostAsync<TurnResult>("/family/v1/owl/turn", new
            {
                envelope.Protocol, envelope.RequestId, envelope.IssuedAtUtc, envelope.ExpiresAtUtc,
                envelope.HouseholdId, envelope.Audience, envelope.ActorId, text, householdDate = date,
                allowedIntents, replyToReceiptId, choice,
            }, ct);
            if (response is null || response.Protocol != Protocol || response.TurnId != turnId
                || response.Status is not ("proposed" or "clarify" or "resumed" or "unsupported" or "unavailable")
                || response.Status is ("proposed" or "resumed" or "clarify") && !ValidRun(response.Coordinator, "owl", "owl", null)
                || response.Target is { } target && !ValidTarget(target) || response.Choices?.Length > 20)
                return null;
            TelegramFamilyIntent? intent = null;
            if (response.Specialist is { } specialist
                && !(ValidRun(specialist, "agenda-specialist", "rooster", response.Coordinator?.ExecutionId)
                    || ValidRun(specialist, "shopping-specialist", "squirrel", response.Coordinator?.ExecutionId))) return null;
            if (response.Status == "proposed")
            {
                if (response.Proposal is not { } proposal || !allowedIntents.Contains(proposal.Kind, StringComparer.Ordinal)
                    || response.Specialist?.Agent != (proposal.Kind.StartsWith("agenda.", StringComparison.Ordinal)
                        ? "agenda-specialist" : "shopping-specialist")) return null;
                intent = HerdFamilyIntentPlanner.ReadProposal(proposal.Kind, proposal.Arguments, response.Target is not null, owl: true);
                if (intent is null || response.Target is not null && intent is
                    (TelegramFamilyIntent.AddShoppingProducts { ListName: not null }
                    or TelegramFamilyIntent.PurchaseShoppingProducts { ListName: not null }
                    or TelegramFamilyIntent.ReadPendingShopping { ListName: not null })) return null;
            }
            if (response.LookupListName is { } lookup)
            {
                if (response.Status != "resumed" || response.Target is not null || response.Proposal is not null
                    || response.Specialist is not null || !lookup.Equals(TelegramFamilyActionPlanning.ShoppingResumeName(text),
                        StringComparison.OrdinalIgnoreCase)) return null;
                intent = new TelegramFamilyIntent.ResumeShopping(lookup);
            }
            if (response.ClockChoices is not null)
            {
                if (response.Status != "clarify" || response.Reason != "ambiguous_time"
                    || response.Specialist?.Agent != "agenda-specialist" || response.ClockChoices is not { Length: 2 } clocks
                    || !TelegramFamilyActionPlanning.TryClockReply(clocks[0], out var first)
                    || !TelegramFamilyActionPlanning.TryClockReply(clocks[1], out var second) || first >= second
                    || TelegramFamilyActionPlanning.ReplaceAmbiguousHour(text, first, second, first) is null) return null;
                intent = new TelegramFamilyIntent.ClarifyTime(first, second);
            }
            return new(turnId, response.Status, intent, response.Target,
                response.Choices?.Where(ValidTarget).ToArray() ?? [], response.Reason);
        }
        catch (JsonException) { return null; }
    }

    public async Task<bool> AcknowledgeAsync(TelegramOwlSubject subject, Guid turnId, Guid receiptId, string outcome,
        Guid? resourceId, string? resourceName, CancellationToken ct)
    {
        var envelope = Envelope(subject, Guid.NewGuid());
        var reply = await PostAsync<AckResult>("/family/v1/owl/ack", new
        {
            envelope.Protocol, envelope.RequestId, envelope.IssuedAtUtc, envelope.ExpiresAtUtc, envelope.HouseholdId,
            envelope.Audience, envelope.ActorId, turnId, receiptId, outcome,
            resource = resourceId is { } id ? new { id, name = resourceName } : null,
        }, ct);
        return reply is { Protocol: Protocol, Status: "recorded" } && reply.ReceiptId == receiptId;
    }

    private async Task<T?> PostAsync<T>(string route, object body, CancellationToken ct) where T : class
    {
        if (options.Value.GetEndpoint() is not { } endpoint) return null;
        try
        {
            using var client = clients.CreateClient(HerdFamilyIntentOptions.SectionName);
            using var response = await client.PostAsJsonAsync(new Uri(endpoint, route), body, Wire, ct);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/json") return null;
            return await response.Content.ReadFromJsonAsync<T>(Wire, ct);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException or UnauthorizedAccessException
            || error is OperationCanceledException && !ct.IsCancellationRequested)
        { return null; }
    }

    private RequestEnvelope Envelope(TelegramOwlSubject subject, Guid id)
    {
        var issued = DateTimeOffset.FromUnixTimeSeconds(time.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
        return new(Protocol, id, issued, issued.AddSeconds(45), subject.HouseholdId, new("telegram-group", subject.PairingId), subject.ActorId);
    }

    private static bool ValidTarget(TelegramOwlTarget value) => value.ResourceId != Guid.Empty && value.TopicId != Guid.Empty
        && !string.IsNullOrWhiteSpace(value.Name) && value.Name.Length <= 200 && !value.Name.Any(char.IsControl);
    private static bool ValidRun(AgentRun? run, string agent, string animal, string? parent) =>
        run is not null && run.Agent == agent && run.Animal == animal && run.ParentExecutionId == parent
        && (agent == "owl" || parent is not null && parent != run.ExecutionId)
        && Guid.TryParseExact(run.ExecutionId, "N", out var id) && id != Guid.Empty;

    private sealed record Audience(string Kind, Guid Id);
    private sealed record RequestEnvelope(string Protocol, Guid RequestId, DateTime IssuedAtUtc, DateTime ExpiresAtUtc,
        Guid HouseholdId, Audience Audience, Guid ActorId);
    private sealed record AgentRun(string Agent, string Animal, string ExecutionId, string? ParentExecutionId);
    private sealed record Proposal(string Kind, JsonElement Arguments);
    private sealed record TurnResult(string Protocol, Guid TurnId, string Status, AgentRun? Coordinator,
        AgentRun? Specialist, Proposal? Proposal, TelegramOwlTarget? Target, string? Reason, TelegramOwlTarget[]? Choices, string[]? ClockChoices, string? LookupListName);
    private sealed record AckResult(string Protocol, Guid ReceiptId, string Status, TelegramOwlTarget? Target);
}
