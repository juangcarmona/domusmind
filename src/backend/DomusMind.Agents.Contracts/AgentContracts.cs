using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomusMind.Agents.Contracts;

// Shared wire records between the core's agent API and the agents host (ADR-0022). They carry no household types:
// work input is opaque JSON text that only the agent and the use case that queued it understand.

/// <summary>Client credentials of the agents host, exchanged for a client token that may only claim work.</summary>
public sealed record AgentTokenRequest(string ClientId, string ClientSecret);

public sealed record AgentTokenResponse(string AccessToken, int ExpiresInSeconds);

/// <summary>Claim request. <paramref name="HostId"/> names the host instance for the lease record.</summary>
public sealed record ClaimWorkRequest(string? HostId);

/// <summary>A claimed item. <paramref name="Input"/> is JSON text for the agent and must never be logged.</summary>
public sealed record WorkItemDto(
    Guid Id,
    string Kind,
    string Agent,
    string Input,
    int Generation,
    int Attempt,
    int MaxAttempts,
    DateTimeOffset DeadlineAt);

/// <summary>The claim result. <paramref name="WorkToken"/> names the item and the lease generation and lives five minutes.</summary>
public sealed record ClaimWorkResponse(WorkItemDto Item, string WorkToken, DateTimeOffset LeaseExpiresAt, IReadOnlyList<string> AllowedTools, IReadOnlyList<string>? EvaluationTools = null,
    IReadOnlyList<string>? AllowedDelegates = null);

/// <summary>Names of the typed tools an agent may be given (ADR-0028). The core decides which of them a claim may use.</summary>
public static class ToolNames
{
    public const string SearchKnowledge = "search_knowledge";
    public const string RecallRememberedFacts = "recall_remembered_facts";
    public const string ReadAgenda = "read_agenda";
    public const string AddShopping = "add_shopping";
    public const string ReadShopping = "read_shopping";
    public const string AskSpecialist = "ask_specialist";
    public const string ProposeSkillVersion = "propose_skill_version";
    public const string ReadSpecialistResult = "read_specialist_result";

    /// <summary>Reads and requests changes on the operator's nodes (Operation, BR-MACHINE-CHANGES). No catalogue agent holds it yet, so the Operation agent group refuses every caller.</summary>
    public const string OperateNodes = "operate_nodes";

    /// <summary>Reads a sensor, device state or presence of a home opened to the requester's household (BR-HOME-ACCESS). The core derives the member and household.</summary>
    public const string ReadHome = "read_home";
    public const string RecallHomeReference = "recall_home_reference";
    public const string RememberHomeReference = "remember_home_reference";
    public const string ListHomeEntities = "list_home_entities";
    public const string InspectHomeSetup = "inspect_home_setup";
    public const string ProposeHomeClassification = "propose_home_classification";

    /// <summary>Prepares one device action for the requester to confirm in Chats. It never acts: only the signed-in member confirms.</summary>
    public const string DiscoverHomeActions = "discover_home_actions";
    public const string OfferHomeAction = "offer_home_action";
}

/// <summary>Request body of <c>read_home</c>: one room and one kind of reading. It names no member, household or home identity; the core derives them.</summary>
public sealed record HomeReadToolRequest(string? Room, string? Kind, string? Home,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EntityId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? RememberedReferenceId = null);

public sealed record HomeReferenceToolResponse(string Status, string? Home = null, Guid? ReferenceId = null);

public sealed record HomeEntitiesToolRequest(string? Home, string? Room, string? Kind, int Offset = 0);
public sealed record HomeEntityToolItem(string Home, string Room, string Kind, string EntityId);
public sealed record HomeEntitiesToolResponse(IReadOnlyList<string> Homes, IReadOnlyList<HomeEntityToolItem> Entities, int? NextOffset);

public sealed record HomeClassificationToolRequest(string[] Homes);
public sealed record HomeClassificationToolHome(string Home, string Status, int Suggested, int NeedsReview);
public sealed record HomeClassificationToolResponse(IReadOnlyList<HomeClassificationToolHome> Homes);

public sealed record HomeSetupToolRequest(string Home, string Domain, string? Room = null, string? EntityId = null, string? Verb = null);
public sealed record HomeSetupEntityToolItem(string EntityId, string? Room, string? Kind, string ReadingStatus, string? ActionStatus, string? ReviewPath);
public sealed record HomeSetupToolResponse(string Status, string Home, IReadOnlyList<HomeSetupEntityToolItem> Entities, bool Truncated);

/// <summary>A home reading with its exact source and age. <paramref name="AgeSeconds"/> is the age when it was read; no age makes it stale.</summary>
public sealed record HomeReadingDto(string Home, string Room, string Kind, string Value, string? Unit, string Source, DateTimeOffset ObservedAt, long AgeSeconds);

/// <summary><paramref name="Outcome"/> is Available, Ambiguous or Unavailable. <paramref name="Reason"/> says NotAvailable or Unreachable when unavailable.</summary>
public sealed record HomeReadToolResponse(string Outcome, HomeReadingDto? Reading, string? Reason, IReadOnlyList<string>? Homes);

public sealed record HomeActionDiscoveryToolRequest(string Home, string EntityId);

public sealed record HomeActionTargetToolRequest(string EntityId, string Operation, JsonElement Arguments, bool UseMaximumIfLower = false);

/// <summary>Request body of <c>offer_home_action</c>. <paramref name="Verb"/> is one of turn_on, turn_off, open, close, lock, unlock.</summary>
public sealed record HomeActionToolRequest(string? Room, string? Kind, string Verb, string? Home,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EntityId = null);

/// <summary>Telegram's work-bound tool accepts a legacy verb or one batch of discovered actions.</summary>
public sealed record TelegramHomeActionToolRequest(string? Room, string? Kind, string? Verb, string? Home,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EntityId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] HomeActionTargetToolRequest[]? Actions = null);

/// <summary><paramref name="Status"/> is Offered, Ambiguous, NotAvailable, SecurityOnlyInWebChats or SecurityOnlyForAdults. An offer carries the code and text the member sees.</summary>
public sealed record HomeActionToolResponse(string Status, string? Description, string? Code, DateTimeOffset? ExpiresAt);

/// <summary>Request body of <c>search_knowledge</c>: the words to look for. It names no member, agent or scope; the core derives them.</summary>
public sealed record KnowledgeSearchToolRequest(string Query, int? Limit);

/// <summary>One passage of the household's papers that the requester may read, with where it came from.</summary>
public sealed record KnowledgePassage(string OwningModule, string SourceId, string Version, string Place, string Text,
    string? DocumentTitle = null, string? DocumentUrl = null);

/// <summary>The answer of the Knowledge agent search. <paramref name="MeaningAvailable"/> is false when the meaning search could not run.</summary>
public sealed record KnowledgeSearchToolResponse(bool MeaningAvailable, IReadOnlyList<KnowledgePassage> Passages);

/// <summary>A scheduled shared Calendar Plan from the requester's household.</summary>
public sealed record ShoppingPendingToolItem(string List, string Name, string? Quantity);
public sealed record ShoppingReadToolResponse(IReadOnlyList<string> Lists, IReadOnlyList<ShoppingPendingToolItem> Pending, bool Truncated);

public sealed record AgendaPlanToolItem(Guid PlanId, string Title, DateOnly Date, TimeOnly? Time, DateOnly? EndDate, TimeOnly? EndTime)
{
    public IReadOnlyList<string> People { get; init; } = [];
}

public sealed record AgendaEntryToolItem(string Kind, string Title, TimeOnly? Time, TimeOnly? EndTime, IReadOnlyList<string> People);

/// <summary>A null day means the household time zone could not resolve a relative day. An empty list for a day is a valid read.</summary>
public sealed record AgendaReadToolResponse(DateOnly? Day, IReadOnlyList<AgendaPlanToolItem> Plans, bool Truncated)
{
    public IReadOnlyList<AgendaEntryToolItem> Entries { get; init; } = [];
    public bool GoogleCalendarsExcluded { get; init; }
    public IReadOnlyList<string> CalendarsNotUpdated { get; init; } = [];
}

public sealed record HeartbeatResponse(DateTimeOffset LeaseExpiresAt);

/// <summary>The model endpoint that answered, as the core recorded it. <paramref name="Kind"/> is one of <see cref="AnsweredByKinds"/>.</summary>
public sealed record AnsweredBy(string Endpoint, string Kind);

/// <summary>The answer text. Who answered is not part of it: the core reads that from its own record of the model calls.</summary>
public sealed record ChatPlanOffer(string Title, DateOnly Date, TimeOnly? Time, string[]? Participants = null, Guid? ReplacesPendingPlan = null);

public sealed record CompleteWorkRequest(
    string Answer, SkillReviewEvidence? SkillReview = null, SkillRollbackPoint? SkillRollback = null, ShoppingAddition? Shopping = null, ChatPlanOffer? Plan = null);

public sealed record ShoppingAddition(string? List, TelegramShoppingItem[] Items, bool FromEarlierQuestions = false);

/// <summary>Reports a failed run. <paramref name="Code"/> is one of <see cref="AgentOutcomeCodes"/>.</summary>
public sealed record FailWorkRequest(string Code, bool Retryable);

public static class AgentOutcomeCodes
{
    public const string ModelUnavailable = "model_unavailable";
    public const string LeaseLost = "lease_lost";
    public const string AgentsUnavailable = "agents_unavailable";
    public const string NoAllowedEndpoint = "no_allowed_endpoint";
    public const string BudgetExhausted = "budget_exhausted";
}

/// <summary>Limits the core enforces on what the host sends.</summary>
public static class AgentLimits
{
    /// <summary>Longest answer the core accepts. The host shortens a longer one deliberately instead of losing the request.</summary>
    public const int MaxAnswerLength = 20000;
}

public static class AnsweredByKinds
{
    public const string Stub = "stub";
    public const string Real = "real";
}

public static class AgentRequestStatuses
{
    public const string Queued = "queued";
    public const string Claimed = "claimed";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Expired = "expired";
    public const string Cancelled = "cancelled";
}

/// <summary>What the specialist is asked and under which key. The key makes a retried delegation create one child (ADR-0022).</summary>
public sealed record DelegateWorkRequest(string Agent, string Question, string Key, string? Part);

/// <summary>The child of a delegation. <paramref name="Status"/> is one of <see cref="ContributionStatuses"/>.</summary>
public sealed record DelegatedWorkResponse(string Key, string Agent, string Part, string Status);

/// <summary>The outcome of a delegated part. <paramref name="Answer"/> is set only when the part completed and the request is still live.</summary>
public sealed record ChildResultResponse(string Key, string Agent, string Part, string Status, string? Answer);

/// <summary>Who did which part of a request, without any text. Shown to the member who asked.</summary>
public sealed record AgentContribution(string Agent, string Part, string Status);

public static class ContributionStatuses
{
    public const string Pending = "pending";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Cancelled = "cancelled";
}

public static class AgentLabels
{
    /// <summary>Longest label of a delegated part. A label names the part; it never carries request text.</summary>
    public const int MaxPartLength = 48;
}

/// <summary>
/// Headers the core's model endpoint adds to a successful answer (ADR-0028 decision 5): which configured endpoint answered
/// and whether it was a development stub or a real model. They carry no content.
/// </summary>
public static class ModelGatewayHeaders
{
    public const string Endpoint = "X-DomusMind-Endpoint";
    public const string AnsweredBy = "X-DomusMind-Answered-By";
}

public sealed record RecallRememberedFactsRequest(string Query);
public sealed record RememberedFactToolItem(string Statement);
public sealed record RecallRememberedFactsResponse(IReadOnlyList<RememberedFactToolItem> Facts, bool ConfirmationRequired);
