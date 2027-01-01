using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Calendar;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Modules.Platform.Requests;

internal sealed record ShoppingView(Guid? ListId, string Status, string? Detail, bool CanUndo, bool CanConfirm);

/// <summary>Serialize private decisions on the turn and commit the receipt with the household change.</summary>
internal sealed class ChatActions(PlatformDbContext db, WorkQueue queue, TimeProvider clock, AgentDocumentEvidence evidence,
    IUserFamilyAccessReader households, IHouseholdReader members, IShoppingLists? lists = null,
    IListWriter? writer = null, IShoppingWriteSession? writes = null, IListChangePublisher? changes = null, ChatPlans? plans = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal sealed record Decision(Guid Id, bool Confirm, bool Plan = false) : ICommand<CallResult<AgentRequestResponse>>;
    internal sealed class DecisionHandler(ICurrentUser user, ChatActions actions)
        : ICommandHandler<Decision, CallResult<AgentRequestResponse>>
    {
        public Task<CallResult<AgentRequestResponse>> Handle(Decision command, CancellationToken ct) =>
            user.UserId is { } owner ? actions.DecideAsync(command, owner, ct)
                : Task.FromResult(CallResult<AgentRequestResponse>.Failed(CallStatus.Unauthorized));
    }

    internal sealed record Receipt(ShoppingView View, string Name, bool Applied = false, Guid[]? Ids = null,
        DateTime[]? Versions = null, ShoppingAddition? Pending = null, DateTimeOffset? Expires = null);

    internal static Receipt? ReceiptOf(string? outcome) =>
        outcome is null ? null : JsonNode.Parse(outcome)?["shopping"]?.Deserialize<Receipt>(Json);

    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/agent-requests/{id:guid}/shopping").RequireAuthorization().WithTags("Agent requests");
        var plans = routes.MapGroup("/api/agent-requests/{id:guid}/plan").RequireAuthorization().WithTags("Agent requests");
        MapDecision(plans, "/confirm", true, plan: true);
        MapDecision(plans, "/cancel", false, plan: true);
        MapDecision(group, "/undo", false);
        MapDecision(group, "/confirm", true);

        void MapDecision(RouteGroupBuilder group, string path, bool confirm, bool plan = false) =>
            group.MapPost(path, async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
                (await dispatcher.Dispatch(new Decision(id, confirm, plan), ct)).ToHttp(Results.Ok))
                .Produces<AgentRequestResponse>()
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status404NotFound);
    }

    private async Task<WorkItem?> LockAsync(Guid id, Guid owner, bool plan, CancellationToken ct)
    {
        if (writes is null || (plan ? plans is null : lists is null || writer is null || changes is null) ||
            await households.GetFamilyIdForUserAsync(owner, ct) is not { } family) return null;
        await queue.LockFamilyAdmissionAsync(family, ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM platform.work_items WHERE id = {id} FOR UPDATE", ct);
        var item = await queue.GetAsync(new WorkItemId(id), ct);
        if (item is not { Kind: AgentRequestPayload.Kind, Depth: 0, CancelledAt: null } ||
            item.Requester != owner || AgentRequestPayload.ConversationIdOf(item.Payload) is null ||
            AgentRequestPayload.FamilyIdOf(item.Payload) != family) return null;
        await writes.JoinAsync(Session(), family, owner, ct);
        if (await households.GetFamilyIdForUserAsync(owner, ct) != family) return null;
        var member = await members.FindMemberByAccountAsync(family, owner, ct);
        return member?.Role switch
        {
            "Adult" when AgentRequestPayload.IsAdultConversation(item.Payload) => item,
            "Child" when AgentRequestPayload.IsChildConversation(item.Payload) => item,
            _ => null
        };
    }

    private ListsSession Session() => new(db.Database.GetDbConnection(), db.Database.CurrentTransaction!.GetDbTransaction());

    internal async Task<CallResult<bool>> CompleteAsync(AgentPrincipal agent, ShoppingAddition? addition, ChatPlanOffer? plan, string outcome, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var item = await LockAsync(agent.ItemId, agent.MemberId, plan is not null, ct);
        if (item is null || item.LeaseGeneration != agent.Generation) return CallResult<bool>.Failed(CallStatus.Conflict);
        if (item.Status == WorkStatus.Completed) return CallResult<bool>.Ok(true);
        var family = AgentRequestPayload.FamilyIdOf(item.Payload)!.Value;
        if (item.Status != WorkStatus.Claimed || item.LeaseExpiresAt <= clock.GetUtcNow() ||
            !await queue.IsFamilyAgentAdmittedAsync(family, item.Agent, ct)) return CallResult<bool>.Failed(CallStatus.Conflict);
        var receipt = addition is null ? null : await PrepareAsync(item, family, agent.MemberId, addition, ct);
        var result = receipt is not null ? Result(outcome, receipt)
            : ChatPlans.Result(outcome, await plans!.PrepareAsync(item, family, agent.MemberId, plan!, ct));
        if (item.LeaseExpiresAt <= clock.GetUtcNow() ||
            await queue.CompleteAsync(item.Id, agent.Generation, result, ct) != LeaseResult.Applied)
            return CallResult<bool>.Failed(CallStatus.Conflict);
        await tx.CommitAsync(ct);
        if (receipt?.Applied == true) changes!.Publish(receipt.View.ListId!.Value);
        return CallResult<bool>.Ok(true);
    }

    private async Task<Receipt> PrepareAsync(WorkItem item, Guid family, Guid owner, ShoppingAddition addition, CancellationToken ct)
    {
        if (addition.Items is null || !ShoppingChanges.ValidProducts(
            addition.Items.Select(item => item is null ? null! : new ShoppingProduct(item.Name, item.Quantity, item.Note)).ToArray()) ||
            addition.List is { } name && !ShoppingChanges.BoundedText(name, 160))
            return Failure("invalid");

        var text = AgentRequestPayload.TextOf(item.Payload);
        bool Stated(string? value) => value is null || text.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase);
        var review = addition.FromEarlierQuestions || !Stated(addition.List)
            || addition.Items.Any(product => !Stated(product.Name) || !Stated(product.Quantity) || !Stated(product.Note));
        if (review)
        {
            var earlier = await queue.ReadEarlierQuestionsAsync(family, owner,
                AgentRequestPayload.ConversationIdOf(item.Payload)!.Value, item.Id, ct);
            bool Known(string? value) => Stated(value) || earlier.Any(question =>
                question.Contains(value!.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!Known(addition.List) || addition.Items.Any(product =>
                !Known(product.Name) || !Known(product.Quantity) || !Known(product.Note)))
                return Failure("invalid");
        }
        Guid? current = null;
        if (addition.List is null)
        {
            var conversation = AgentRequestPayload.ConversationIdOf(item.Payload)!.Value;
            current = ReceiptOf(await queue.CurrentShoppingAsync(family, owner, conversation, ct))?.View.ListId;
        }
        var candidates = await lists!.FindAsync(new(family, CaseInsensitiveName: addition.List, ListId: current, Take: 2), Session(), ct);
        if (candidates.Count != 1) return Failure(candidates.Count == 0 ? "missing" : "ambiguous");
        var target = candidates[0];
        var preview = new Receipt(new(target.Id, "confirm", null, false, true), target.Name, Pending: addition,
            Expires: clock.GetUtcNow().Add(FamilyPlanPlanning.OfferLifetime));
        return review ? preview : await ApplyAsync(family, owner, preview, ct);
    }

    private async Task<Receipt> ApplyAsync(Guid family, Guid owner, Receipt receipt, CancellationToken ct)
    {
        var id = receipt.View.ListId!.Value;
        await lists!.LockAsync(Session(), id, null, ct);
        var list = await lists.GetAsync(family, id, Session(), ct);
        if (list is null || list.Name != receipt.Name) return Failure("missing");
        var member = await members.FindMemberByAccountAsync(family, owner, ct);
        if (member is not { Role: "Adult" or "Child" }) return Failure("unavailable");
        var products = receipt.Pending!.Items.Select(x => new ShoppingProduct(x.Name, x.Quantity, x.Note));
        var ids = await ShoppingChanges.AddAsync(writer!, family, id, member.Id, owner, products, ct);
        var saved = await lists.GetAsync(family, id, Session(), ct);
        var items = saved!.Items.Where(x => ids.Contains(x.Id)).OrderBy(x => x.Order).ToArray();
        if (items.Length != ids.Length) throw new InvalidOperationException("Incomplete shopping batch.");
        return new(new(id, "added", null, true, false), list.Name, true,
            [.. items.Select(x => x.Id)], [.. items.Select(x => x.ChangedAtUtc)], receipt.Pending);
    }

    private async Task<CallResult<AgentRequestResponse>> DecideAsync(Decision command, Guid owner, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var item = await LockAsync(command.Id, owner, command.Plan, ct);
        if (item is not { Status: WorkStatus.Completed })
            return CallResult<AgentRequestResponse>.Failed(CallStatus.NotFound);
        var family = AgentRequestPayload.FamilyIdOf(item.Payload)!.Value;
        if (command.Plan)
        {
            if (!await evidence.IsCurrentAsync(item, owner, ct))
                return CallResult<AgentRequestResponse>.Ok(AgentDocumentEvidence.Withhold(GetAgentRequest.ToResponse(item, [])));
            if (ChatPlans.ReceiptOf(item.Outcome) is not { } offer)
                return CallResult<AgentRequestResponse>.Failed(CallStatus.NotFound);
            if (offer.View.CanConfirm)
            {
                var decision = offer.Expires <= clock.GetUtcNow() ? offer.Close("expired")
                    : !command.Confirm ? offer.Close("cancelled")
                    : !await queue.IsFamilyAgentAdmittedAsync(family, item.Agent, ct) ? offer.Close("unavailable")
                    : await plans!.ConfirmAsync(family, owner, offer, ct);
                item.Outcome = ChatPlans.Result(item.Outcome!, decision);
                await queue.SaveChatDecisionAsync(item.Id, item.Outcome, ct);
                await tx.CommitAsync(ct);
            }
            return CallResult<AgentRequestResponse>.Ok(GetAgentRequest.ToResponse(item, []));
        }
        if (ReceiptOf(item.Outcome) is not { } receipt || !await evidence.IsCurrentAsync(item, owner, ct))
            return CallResult<AgentRequestResponse>.Failed(CallStatus.NotFound);
        if (command.Confirm && receipt.View.CanConfirm)
        {
            receipt = receipt.Expires <= clock.GetUtcNow() ? Failure("expired")
                : !await queue.IsFamilyAgentAdmittedAsync(family, item.Agent, ct) ? Failure("unavailable")
                : await ApplyAsync(family, owner, receipt, ct);
        }
        else if (!command.Confirm && receipt.View.CanUndo)
            receipt = await UndoAsync(family, owner, receipt, ct);
        else
            return CallResult<AgentRequestResponse>.Ok(GetAgentRequest.ToResponse(item, []));

        item.Outcome = Result(item.Outcome!, receipt);
        await queue.SaveChatDecisionAsync(item.Id, item.Outcome, ct);
        await tx.CommitAsync(ct);
        if (receipt.View.Status is "added" or "undone") changes!.Publish(receipt.View.ListId!.Value);
        return CallResult<AgentRequestResponse>.Ok(GetAgentRequest.ToResponse(item, []));
    }

    private async Task<Receipt> UndoAsync(Guid family, Guid owner, Receipt receipt, CancellationToken ct)
    {
        var id = receipt.View.ListId!.Value;
        var ids = receipt.Ids!;
        await lists!.LockAsync(Session(), id, ids, ct);
        var list = await lists.GetAsync(family, id, Session(), ct);
        if (list is null) return receipt with { View = new(null, "missing", null, false, false) };
        var items = list.Items.Where(x => ids.Contains(x.Id)).ToArray();
        var changed = ShoppingChanges.Changed(items, ids, receipt.Versions!);
        string? detail = null;
        if (changed is not null)
        {
            var person = changed.ChangedByMemberId is { } member ? await members.FindMemberAsync(family, member, ct) : null;
            detail = person is null ? changed.Name : $"{person.DisplayName} · {changed.Name}";
        }
        var untouched = changed is null && items.Length == ids.Length;
        if (untouched) await ShoppingChanges.RemoveAddedAsync(writer!, id, items, owner, ct);
        return receipt with { View = new(id, untouched ? "undone" : "changed", detail, false, false) };
    }

    private static Receipt Failure(string status) => new(new(null, status, null, false, false), "");

    private static string Result(string outcome, Receipt receipt)
    {
        var result = JsonNode.Parse(outcome)!.AsObject();
        result["shopping"] = JsonSerializer.SerializeToNode(receipt, Json);
        result["answer"] = receipt.Pending is { } batch
            ? receipt.Name + "\n" + string.Join("\n", batch.Items.Select(x =>
                string.Join(" · ", new[] { x.Name, x.Quantity, x.Note }.Where(value => value is not null))))
            : receipt.View.Status;
        return result.ToJsonString();
    }
}
