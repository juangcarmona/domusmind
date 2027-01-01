using System.Data.Common;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramConversationTools(DomusMindDbContext db, TelegramReadAuthority authority,
    TelegramInvocationAdmission admission, TelegramAudienceContext context, TimeProvider clock,
    IHomeConversations? homes = null, TelegramGroupDocumentAnswers? documents = null,
    ITelegramShoppingActions? shopping = null, IHomeActions? homeActions = null,
    TelegramAssignmentConversation? assignments = null, TelegramConversationMemory? memory = null) : ITelegramConversationTools
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    private static readonly JsonSerializerOptions RecentWire = new(Wire)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions Compact = new(Wire) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    internal sealed record SharedRead(TelegramQuestion Question, string Digest, Guid? AssetGrantId = null, long? AssetGrantRevision = null);
    internal sealed record DocumentRead(long Revision, IReadOnlyList<GroupDocumentEvidence> Evidence);
    internal sealed record Search(string Query);

    internal Task<bool> IsFamilyPromptAsync(Guid id, CancellationToken ct) =>
        db.Set<TelegramExecutionRecord>().AnyAsync(x => x.Id == id && x.IsFamilyAction, ct);

    internal async Task<AuthorizedTelegramRead?> AccessAsync(TelegramExecutionRecord row, CancellationToken ct)
    {
        if (!await admission.IsCurrentAsync(row, ct)) return null;
        var access = await authority.AuthorizeAsync(row.GrantId, row.BindingId, ct);
        return access is { Grant.AllowInference: true, RequesterUserId: not null } ? access : null;
    }

    private Task<TelegramExecutionRecord?> ExecutionAsync(TelegramPlanningScope scope, CancellationToken ct) =>
        db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row => row.Id == scope.ExecutionId
            && row.PairingId == scope.PairingId && row.FamilyId == scope.HouseholdId && row.State == "Producing", ct);

    public async Task<IReadOnlyList<string>> AllowedAsync(TelegramPlanningScope scope, CancellationToken ct)
    {
        if (await ExecutionAsync(scope, ct) is not { } row || await AccessAsync(row, ct) is not { } access) return [];
        var available = new List<string> { TelegramToolNames.AskClarification };
        if (memory is not null) available.Add(TelegramToolNames.ReadRecentMessages);
        if (access.Scope.Allows("Agenda")) available.Add(ToolNames.ReadAgenda);
        if (assignments is not null && access.Scope.Allows("Agenda") && await assignments.IsManagerAsync(row.FamilyId, access.RequesterUserId, ct))
            available.Add(TelegramToolNames.OfferAgendaAssignment);
        if (access.Scope.Allows("Lists")) available.AddRange([ToolNames.ReadShopping, TelegramToolNames.ReadSharedLists]);
        if (access.Scope.Allows("Tasks")) available.Add(TelegramToolNames.ReadTasks);
        if (access.Scope.Allows("Areas")) available.Add(TelegramToolNames.ReadAreas);
        if (await AssetAccessAsync(access, row.BindingId, ct) is not null) available.Add(TelegramToolNames.ReadAssets);
        if (shopping is not null && (TelegramShoppingAuthority.ConsentIsCurrent(access.Pairing, familyAction: true)
            || access.RequesterUserId == access.Pairing.ManagerUserId))
        {
            if (access.Scope.Allows("Agenda")) available.Add(TelegramToolNames.OfferPlan);
            if (access.Scope.Allows("Lists")) available.Add(TelegramToolNames.OfferShopping);
        }
        if (homeActions is not null) available.Add(ToolNames.OfferHomeAction);
        if (homeActions is not null && homes is not null) available.Add(ToolNames.DiscoverHomeActions);
        if (homes is not null) available.AddRange([ToolNames.ListHomeEntities, ToolNames.ReadHome]);
        if (documents is { Enabled: true } && TelegramGroupDocumentAnswers.ConsentRevision(access.Pairing) > 0)
            available.Add(ToolNames.SearchKnowledge);
        return available;
    }

    public async Task<TelegramToolResult?> InvokeAsync(TelegramPlanningScope scope, string name, JsonElement arguments, CancellationToken ct)
    {
        if (await ExecutionAsync(scope, ct) is not { } row || await AccessAsync(row, ct) is not { } access) return null;
        try
        {
            var result = name switch
            {
                TelegramToolNames.AskClarification => Clarify(arguments),
                TelegramToolNames.ReadRecentMessages when memory is not null => await ReadRecentAsync(row, arguments, ct),
                ToolNames.ListHomeEntities => await ReadCatalogueAsync(row, access, arguments.Deserialize<HomeEntitiesToolRequest>(Wire), ct),
                ToolNames.ReadHome => await ReadHomeAsync(row, access, arguments.Deserialize<HomeReadToolRequest>(Wire), ct),
                TelegramToolNames.OfferAgendaAssignment when assignments is not null =>
                    await assignments.OfferAsync(row, access, arguments.Deserialize<TelegramAgendaAssignmentRequest>(Wire), ct),
                TelegramToolNames.OfferPlan => PlanOffer(arguments.Deserialize<TelegramPlanOffer>(Wire)),
                TelegramToolNames.OfferShopping => ShoppingOffer(arguments.Deserialize<TelegramShoppingOffer>(Wire)),
                ToolNames.DiscoverHomeActions => await DiscoverActionsAsync(row, access, arguments.Deserialize<HomeActionDiscoveryToolRequest>(Wire), ct),
                ToolNames.OfferHomeAction => HomeOffer(arguments.Deserialize<TelegramHomeActionToolRequest>(Wire)),
                ToolNames.SearchKnowledge => await SearchAsync(row, access, arguments.Deserialize<Search>(Wire), ct),
                TelegramToolNames.ReadAssets when await AssetAccessAsync(access, row.BindingId, ct) is { } assets =>
                    await ReadSharedAsync(assets, new(name, arguments), ct),
                _ => await ReadSharedAsync(access, new(name, arguments), ct),
            };
            var isReadEvidence = result?.Evidence is { Tool: "home" or "shared" or "documents" };
            return !isReadEvidence || await IsCurrentAsync(row, [result!.Evidence!], direct: false, null, ct)
                ? result : null;
        }
        catch (JsonException) { return null; }
        catch (TelegramOperationException) { return null; }
    }

    private sealed record Clarification(string Question);

    private static TelegramToolResult? Clarify(JsonElement arguments) =>
        arguments.Deserialize<Clarification>(Wire)?.Question is { Length: > 1 and <= 240 } question
            && question[^1] == '?' && !question.Any(char.IsControl)
            ? Reply("The core will send this single question to the requester.", TelegramToolNames.AskClarification, question)
            : null;

    private sealed record LookBack(string Reference, int Limit = 12);

    private async Task<TelegramToolResult?> ReadRecentAsync(TelegramExecutionRecord row, JsonElement arguments, CancellationToken ct)
    {
        if (arguments.Deserialize<LookBack>(Wire) is not { Reference: "plan" or "list" or "other", Limit: >= 1 } lookBack
            || lookBack.Limit > TelegramConversationMemory.RecentLimit) return null;
        var requester = await db.Set<TelegramIdentityBindingRecord>().Where(x => x.Id == row.BindingId)
            .Select(x => (long?)x.TelegramUserId).SingleOrDefaultAsync(ct);
        var lines = await memory!.RecentAsync(row, requester, ct, lookBack.Limit);
        if (!await admission.IsCurrentAsync(row, ct)) return null;
        var output = JsonSerializer.Serialize(new { recentMessages = lines }, RecentWire);
        if (output.Length > 22000)
            output = JsonSerializer.Serialize(new { recentMessages = lines.TakeLast(25) }, RecentWire);
        return new(output, new(TelegramToolNames.ReadRecentMessages, JsonSerializer.SerializeToElement(true)));
    }

    private async Task<AuthorizedTelegramRead?> AssetAccessAsync(AuthorizedTelegramRead conversation, Guid? binding, CancellationToken ct)
    {
        if (conversation.Scope.Allows("Assets")) return conversation;
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(item => item.PairingId == conversation.Pairing.Id && item.PairingGeneration == conversation.Pairing.Generation
                && item.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var grant in grants)
        {
            if (TelegramReadScope.Parse(grant)?.Allows("Assets") == true
                && await authority.AuthorizeAsync(grant.Id, binding, ct) is { } access) return access;
        }
        return null;
    }

    private async Task<bool> IsSharedCurrentAsync(AuthorizedTelegramRead access, Guid? binding, SharedRead shared, CancellationToken ct)
    {
        if (shared.Question.Capability == "Assets")
        {
            if (shared.AssetGrantId is not { } grantId || await authority.AuthorizeAsync(grantId, binding, ct) is not { } assets
                || assets.Grant.Revision != shared.AssetGrantRevision || assets.Pairing.Id != access.Pairing.Id)
                return false;
            access = assets;
        }
        return shared.Digest == Digest(JsonSerializer.SerializeToUtf8Bytes(await context.ReadAsync(access, shared.Question, ct), Wire));
    }

    private async Task<TelegramToolResult?> ReadSharedAsync(AuthorizedTelegramRead access, TelegramToolCall call, CancellationToken ct)
    {
        var capability = call.Name switch
        {
            ToolNames.ReadAgenda => "Agenda",
            ToolNames.ReadShopping or TelegramToolNames.ReadSharedLists => "Lists",
            TelegramToolNames.ReadTasks => "Tasks",
            TelegramToolNames.ReadAreas => "Areas",
            TelegramToolNames.ReadAssets => "Assets",
            _ => null,
        };
        if (capability is null || !access.Scope.Allows(capability)) return null;
        var range = call.Arguments.Deserialize<TelegramDayRange>(Wire);
        if (range is null || (range.From is null) != (range.To is null)
            || capability == "Agenda" && range.From is null
            || capability is not ("Agenda" or "Tasks") && range.From is not null) return null;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), access.Scope.TimeZone).DateTime);
        var from = range.From ?? today;
        var to = range.To ?? today;
        if (from <= DateOnly.MinValue || to >= DateOnly.MaxValue || to < from || to.DayNumber - from.DayNumber > 30) return null;
        var query = new TelegramQuestion(capability, from, to, IsAction: false, NeedsInference: true, Clarification: null, HasExplicitPeriod: range.From.HasValue,
            PendingShopping: call.Name == ToolNames.ReadShopping,
            PersonalCalendars: range.Mine ? TelegramPersonalCalendars.Requester : TelegramPersonalCalendars.BusyTime);
        var answer = await context.ReadAsync(access, query, ct);
        return new(JsonSerializer.Serialize(answer, Compact), SharedEvidence(query, answer, capability == "Assets" ? access.Grant : null));
    }

    private async Task<TelegramToolResult?> ReadCatalogueAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        HomeEntitiesToolRequest? input, CancellationToken ct)
    {
        if (homes is null || input is null || !ValidRoom(input.Room, input.Home, input.Kind) || input.Offset < 0) return null;
        var result = await homes.ListAsync(Asker(row, access), new(input.Home, input.Room, input.Kind, input.Offset), ct);
        return Reply(new { result.Homes, result.Entities, result.NextOffset }, "home", result.Disclosure);
    }

    private async Task<TelegramToolResult?> DiscoverActionsAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        HomeActionDiscoveryToolRequest? input, CancellationToken ct)
    {
        if (homes is null || homeActions is null || input?.Home is not { Length: > 0 and <= 200 } ||
            input.EntityId is not { Length: > 0 and <= 255 }) return null;
        var asker = Asker(row, access);
        var reading = await homes.ReadAsync(asker, new(null, null, input.Home, input.EntityId), ct);
        if (reading.Disclosure is not { Count: > 0 } disclosure)
            return Reply(new { actions = Array.Empty<HomeDeviceAction>() }, "home", Array.Empty<HomeReadRevision>());
        var discovered = await homeActions.DiscoverAsync(asker, input.Home, input.EntityId, ct);
        var guidance = discovered.Status == HomeOfferStatus.ActionConsentRequired
            ? TelegramHomeAnswers.RenderOffer(new(discovered.Status))
            : null;
        return Reply(new { status = discovered.Status.ToString(), discovered.Actions, guidance }, "home", disclosure);
    }

    private async Task<TelegramToolResult?> ReadHomeAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        HomeReadToolRequest? input, CancellationToken ct)
    {
        if (homes is null || input is null || input.RememberedReferenceId is not null || !ValidRoom(input.Room, input.Home, input.Kind)
            || input.EntityId is { Length: > 255 }
            || string.IsNullOrEmpty(input.EntityId) && (string.IsNullOrWhiteSpace(input.Room) || string.IsNullOrWhiteSpace(input.Kind)))
            return null;
        var result = await homes.ReadAsync(Asker(row, access), new(input.Room, input.Kind, input.Home, string.IsNullOrEmpty(input.EntityId) ? null : input.EntityId), ct);
        return Reply(new { outcome = result.Outcome.ToString(), result.Reading, reason = result.Reason?.ToString(), result.Homes },
            "home", result.Disclosure ?? []);
    }

    private async Task<TelegramToolResult?> SearchAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access, Search? input, CancellationToken ct)
    {
        var revision = TelegramGroupDocumentAnswers.ConsentRevision(access.Pairing);
        if (documents is null || revision <= 0 || !TelegramFamilyIntentParser.BoundedText(input?.Query, 320)) return null;
        var document = AsDocument(row, revision);
        var result = await documents.ReadForAgentAsync(document, input!.Query, ct);
        return result is null ? null : Reply(new { result.Parts }, "documents", new DocumentRead(revision, result.DocumentEvidence ?? []));
    }

    internal static TelegramToolEvidence SharedEvidence(TelegramQuestion query, TelegramReadProjection answer,
        TelegramReadGrantRecord? assetGrant = null) =>
        new("shared", JsonSerializer.SerializeToElement(new SharedRead(query,
            Digest(JsonSerializer.SerializeToUtf8Bytes(answer, Wire)), assetGrant?.Id, assetGrant?.Revision), Wire));

    internal async Task<bool> IsCurrentAsync(TelegramExecutionRecord row, IReadOnlyList<TelegramToolEvidence> evidence, bool direct, Guid? conversationGrantId, CancellationToken ct)
    {
        try { return await CheckEvidenceAsync(row, evidence, direct, conversationGrantId, ct); }
        catch (Exception error) when (error is JsonException or TelegramOperationException or TimeoutException
            || error is DbException { IsTransient: true }
            || error is InvalidOperationException { InnerException: TimeoutException or DbException { IsTransient: true } })
        {
            return false;
        }
    }

    private async Task<bool> CheckEvidenceAsync(TelegramExecutionRecord row, IReadOnlyList<TelegramToolEvidence> evidence,
        bool direct, Guid? conversationGrantId, CancellationToken ct)
    {
        var access = conversationGrantId is { } grantId ? await authority.AuthorizeAsync(grantId, row.BindingId, ct) : direct ? await authority.AuthorizeAsync(row.GrantId, row.BindingId, ct) : await AccessAsync(row, ct);
        if (access is null || conversationGrantId.HasValue && !access.Grant.AllowInference) return false;
        foreach (var item in evidence)
        {
            var current = item.Tool switch
            {
                // Deletion removes the originating request even when the audience and grant remain valid.
                TelegramToolNames.ReadRecentMessages => memory is null || await memory.HasRequestAsync(row, ct),
                "assignment-preview" when assignments is not null && item.Data.Deserialize<AgendaAssignmentReview>(Wire) is { } review =>
                    await assignments.IsCurrentAsync(row, access, review.Version, ct),
                "home-action" when homeActions is not null && item.Data.GetString() is { } code =>
                    await homeActions.IsDisclosureCurrentAsync(Asker(row, access), code, ct),
                "home" when homes is not null && item.Data.Deserialize<HomeReadRevision[]>(Wire) is { Length: > 0 } revisions =>
                    await homes.IsDisclosureCurrentAsync(Asker(row, access), revisions, ct),
                "shared" when item.Data.Deserialize<SharedRead>(Wire) is { } shared =>
                    await IsSharedCurrentAsync(access, row.BindingId, shared, ct),
                "documents" when documents is not null && item.Data.Deserialize<DocumentRead>(Wire) is { } document =>
                    await documents.IsCurrentAsync(AsDocument(row, document.Revision), document.Evidence, ct, composed: true),
                _ => false,
            };
            if (!current) return false;
        }
        return true;
    }

    private static TelegramExecutionRecord AsDocument(TelegramExecutionRecord row, long revision) => new()
    {
        Id = row.Id, FamilyId = row.FamilyId, PairingId = row.PairingId, BotId = row.BotId, ChatId = row.ChatId,
        BindingId = row.BindingId, BindingRevision = row.BindingRevision, PairingGeneration = row.PairingGeneration,
        StreamEpoch = row.StreamEpoch, GrantRevision = revision, IsDocumentSearch = true,
    };
    private static HomeAsker Asker(TelegramExecutionRecord row, AuthorizedTelegramRead access) =>
        new(row.FamilyId, access.RequesterUserId!.Value, HomeChannel.Telegram, row.PairingId);
    private static bool ValidRoom(string? room, string? home, string? kind) =>
        (room?.Length ?? 0) <= 200 && (home?.Length ?? 0) <= 200 && (kind?.Length ?? 0) <= 100;
    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static TelegramToolResult Reply<T>(object result, string tool, T evidence) =>
        new(JsonSerializer.Serialize(result, Wire), evidence is Array { Length: 0 }
            ? null : new(tool, JsonSerializer.SerializeToElement(evidence, Wire)));
}
