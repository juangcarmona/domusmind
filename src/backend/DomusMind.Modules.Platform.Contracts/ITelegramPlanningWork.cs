namespace DomusMind.Modules.Platform.Contracts;

public sealed record TelegramPlanningScope(Guid ExecutionId, Guid HouseholdId, Guid PairingId);
public sealed record TelegramPlanningInput(TelegramPlanningScope Scope, string Text, DateTimeOffset LocalTime, string TimeZone,
    string LanguageCode, string? Requester, IReadOnlyList<TelegramPlanningTurn>? RecentExchange = null, bool GroupMessagesSinceExchange = false);
public sealed record TelegramPlanningTurn(DateTime SentAtUtc, string Request, string Answer, string? OfferState, bool RepliedTo = false, Guid? PendingPlanReference = null);
public sealed record TelegramPlanningReply(string Plan, IReadOnlyList<RememberedFactVersion> FactEvidence,
    IReadOnlyList<TelegramToolEvidence>? ToolEvidence = null);

/// <summary>Interpretation leased to the local agent host. The owning Telegram slice validates the result.</summary>
public interface ITelegramPlanningWork
{
    Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken cancellationToken);
    async Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken cancellationToken) =>
        await InterpretAsync(input, cancellationToken) is { } plan ? new(plan, []) : null;
}

/// <summary>Resolves the real actor under the current Telegram execution, binding, pairing and consent.</summary>
public interface ITelegramPlanningAuthority
{
    Task<Guid?> ResolveAsync(TelegramPlanningScope scope, CancellationToken cancellationToken);
    Task<Guid?> ResolveFactAudienceAsync(TelegramPlanningScope scope, CancellationToken cancellationToken) =>
        Task.FromResult<Guid?>(null);
}

public sealed record TelegramToolEvidence(string Tool, System.Text.Json.JsonElement Data);
public sealed record TelegramToolResult(string Output, TelegramToolEvidence? Evidence);

public interface ITelegramConversationTools
{
    Task<IReadOnlyList<string>> AllowedAsync(TelegramPlanningScope scope, CancellationToken ct);
    Task<TelegramToolResult?> InvokeAsync(TelegramPlanningScope scope, string name, System.Text.Json.JsonElement arguments, CancellationToken ct);
}
