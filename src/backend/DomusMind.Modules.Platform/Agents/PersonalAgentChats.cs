using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>One private web conversation per personal agent. The public family-agent request path cannot submit personal work.</summary>
internal static class PersonalAgentChats
{
    internal static void AddHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<ListOptions, CallResult<IReadOnlyList<PersonalAgentChatOption>>>, Handler>();
        services.AddScoped<IQueryHandler<Read, CallResult<PersonalAgentChatView>>, Handler>();
        services.AddScoped<ICommandHandler<Confirm, CallResult<bool>>, Handler>();
        services.AddScoped<ICommandHandler<Send, CallResult<PersonalAgentMessageAccepted>>, Handler>();
    }

    internal sealed record ListOptions : IQuery<CallResult<IReadOnlyList<PersonalAgentChatOption>>>;
    internal sealed record Read(Guid Id) : IQuery<CallResult<PersonalAgentChatView>>;
    internal sealed record Confirm(Guid Id, ConfirmPersonalAgent Body) : ICommand<CallResult<bool>>;
    internal sealed record Send(Guid Id, NewPersonalAgentMessage Body) : ICommand<CallResult<PersonalAgentMessageAccepted>>;
    private sealed record Caller(Guid Household, Guid Account, HouseholdMember Member);

    private sealed class Handler(PlatformDbContext db, WorkQueue queue, ICurrentUser user, IUserFamilyAccessReader access,
        IHouseholdReader members, PersonalAgentRetirement retirement, TimeProvider clock, IOptions<WorkQueueOptions> options,
        AgentDocumentEvidence evidence)
        : IQueryHandler<ListOptions, CallResult<IReadOnlyList<PersonalAgentChatOption>>>,
          IQueryHandler<Read, CallResult<PersonalAgentChatView>>,
          ICommandHandler<Confirm, CallResult<bool>>,
          ICommandHandler<Send, CallResult<PersonalAgentMessageAccepted>>
    {
        public async Task<CallResult<IReadOnlyList<PersonalAgentChatOption>>> Handle(ListOptions query, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<IReadOnlyList<PersonalAgentChatOption>>();
            var owned = await db.PersonalAgentDrafts.AsNoTracking().Where(draft =>
                    draft.HouseholdId == caller.Household && draft.OwnerAccountId == caller.Account &&
                    draft.MemberId == caller.Member.Id && !draft.Paused && draft.ActiveRevision == draft.Revision)
                .OrderBy(draft => draft.Name).ThenBy(draft => draft.Id).ToListAsync(ct);
            var options = new List<PersonalAgentChatOption>();
            foreach (var draft in owned)
            {
                if (await RetirementStatusAsync(draft.Id, ct) == CallStatus.Ok &&
                    await AuthorizedExecutionAsync(draft, ct) is not null)
                    options.Add(new(draft.Id, draft.Name));
            }

            return await CurrentAsync(ct) != caller
                ? CallResult<IReadOnlyList<PersonalAgentChatOption>>.Failed(CallStatus.Forbidden)
                : CallResult<IReadOnlyList<PersonalAgentChatOption>>.Ok(options);
        }

        public async Task<CallResult<PersonalAgentChatView>> Handle(Read query, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentChatView>();
            var definition = await db.PersonalAgentDrafts.AsNoTracking().SingleOrDefaultAsync(draft =>
                draft.Id == query.Id && draft.HouseholdId == caller.Household, ct);
            if (definition is null || !await CanReadAsync(caller, definition, ct))
                return CallResult<PersonalAgentChatView>.Failed(CallStatus.NotFound);

            var householdAuthorization = await queue.ReadOpenHouseholdExecutionAsync(caller.Household, ct);
            var authorization = await AuthorizedExecutionAsync(definition, ct);
            var revisionRetired = await retirement.IsRevisionRetiredAsync(definition.Revision, ct);
            if (revisionRetired is null) return CallResult<PersonalAgentChatView>.Failed(CallStatus.Unavailable);
            var active = IsConfirmed(definition);
            var isOwner = Owns(caller, definition);
            var canActivate = isOwner && MatchesDisclosure(caller.Member, definition);
            var state = revisionRetired.Value ? "superseded" : isOwner && !canActivate ? "role_changed" :
                !active ? "draft" : authorization is not null ? "running" :
                householdAuthorization is null ? "household_stopped" : "paused";
            var work = await db.WorkItems.AsNoTracking()
                .Where(item => item.Kind == PersonalAgentWork.Kind && item.Agent == definition.Id.ToString("D") &&
                    item.Requester == definition.OwnerAccountId && item.Depth == 0)
                .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                .Take(50).ToListAsync(ct);
            var turns = new List<PersonalAgentTurn>();
            foreach (var item in work.AsEnumerable().Reverse())
            {
                if (PersonalAgentWorkAdmission.Read(item.Agent, item.Payload) is not { } payload ||
                    payload.HouseholdId != definition.HouseholdId || payload.MemberId != definition.MemberId ||
                    payload.OwnerAccountId != definition.OwnerAccountId || payload.ConversationId != definition.Id)
                    continue;
                var open = item.Status is WorkStatus.Queued or WorkStatus.Claimed;
                var stale = payload.Revision != definition.Revision ||
                    payload.ExecutionAuthorizationId != definition.ExecutionAuthorizationId ||
                    payload.HouseholdExecutionId != authorization;
                var status = item.CancelledAt is not null || (open && stale) ? WorkStatus.Cancelled : item.Status;
                var answer = status == WorkStatus.Completed ? AgentRequestPayload.AnswerOf(item.Outcome) : null;
                if (answer is not null && !await evidence.CanDiscloseAsync(item, caller.Account, ct, payload.HouseholdId))
                    answer = null;
                turns.Add(new PersonalAgentTurn(item.Id.Value, payload.Text, status, answer));
            }

            // Finish with the current consent/audience and retirement fence, including late withdrawal during history reads.
            var visible = await CheckForReadAsync(caller, definition, ct);
            return visible != CallStatus.Ok
                ? CallResult<PersonalAgentChatView>.Failed(visible)
                : CallResult<PersonalAgentChatView>.Ok(new PersonalAgentChatView(definition.Id, definition.Revision,
                    definition.Name, definition.Purpose, state,
                    !active && canActivate && !revisionRetired.Value, authorization is not null && canActivate,
                    active && !revisionRetired.Value && householdAuthorization is not null && (!isOwner || canActivate),
                    isOwner && canActivate && definition.DisclosedChildDraft, turns, definition.Portrait,
                    PersonalAgentTypes.Tools(definition.AgentType, definition.DisclosedChildDraft)));
        }

        public async Task<CallResult<bool>> Handle(Confirm command, CancellationToken ct)
        {
            if (!command.Body.AcknowledgedScope || command.Body.Revision == Guid.Empty)
                return CallResult<bool>.Failed(CallStatus.Invalid);
            if (await CurrentAsync(ct) is not { } caller) return Refused<bool>();

            await using var mutation = await db.Database.BeginTransactionAsync(ct);
            await queue.LockFamilyAdmissionAsync(caller.Household, ct);
            var definition = await LockOwnedAsync(caller, command.Id, ct);
            var scope = await CheckOwnerAsync(caller, definition, ct);
            if (scope != CallStatus.Ok || definition is null) return CallResult<bool>.Failed(scope);
            if (definition.Revision != command.Body.Revision ||
                await retirement.IsRevisionRetiredAsync(definition.Revision, ct) is not false ||
                await queue.ReadOpenHouseholdExecutionAsync(caller.Household, ct) is null)
                return CallResult<bool>.Failed(CallStatus.Conflict);

            if (!IsConfirmed(definition))
            {
                definition.ActiveRevision = definition.Revision;
                definition.ExecutionAuthorizationId = Guid.NewGuid();
                definition.Paused = false;
                await db.SaveChangesAsync(ct);
            }

            await mutation.CommitAsync(ct);
            return CallResult<bool>.Ok(true);
        }

        public async Task<CallResult<PersonalAgentMessageAccepted>> Handle(Send command, CancellationToken ct)
        {
            if (command.Body.Text?.Trim() is not { Length: > 0 and <= CreateAgentRequest.MaxTextLength } text ||
                command.Body.RequestId == Guid.Empty || command.Body.Revision == Guid.Empty)
                return CallResult<PersonalAgentMessageAccepted>.Failed(CallStatus.Invalid);
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentMessageAccepted>();

            await using var mutation = await db.Database.BeginTransactionAsync(ct);
            await queue.LockFamilyAdmissionAsync(caller.Household, ct);
            var definition = await LockOwnedAsync(caller, command.Id, ct);
            var scope = await CheckOwnerAsync(caller, definition, ct);
            if (scope != CallStatus.Ok || definition is null)
                return CallResult<PersonalAgentMessageAccepted>.Failed(scope);
            if (definition.Revision != command.Body.Revision ||
                await AuthorizedExecutionAsync(definition, ct) is not { } householdAuthorization ||
                definition.ExecutionAuthorizationId is not { } personalAuthorization)
                return CallResult<PersonalAgentMessageAccepted>.Failed(CallStatus.Conflict);

            var request = new PersonalAgentWorkAdmission.StoredRequest(definition.Id, definition.Revision,
                caller.Household, caller.Member.Id, caller.Account, definition.Id, personalAuthorization, householdAuthorization, text);
            var id = await queue.EnqueueAsync(new EnqueueRequest(PersonalAgentWork.Kind, definition.Id.ToString("D"),
                PersonalAgentWorkAdmission.Write(request),
                $"personal-agent:{caller.Household:N}:{caller.Account:N}:{definition.Id:N}:{definition.Revision:N}:{command.Body.RequestId:N}",
                clock.GetUtcNow() + options.Value.RequestDeadline, options.Value.RequestMaxAttempts,
                Requester: caller.Account, Routing: WorkRouting.LocalOnly), ct);
            await mutation.CommitAsync(ct);
            return CallResult<PersonalAgentMessageAccepted>.Ok(new(id.Value));
        }

        private async Task<Guid?> AuthorizedExecutionAsync(PersonalAgentDraft definition, CancellationToken ct)
        {
            if (!IsConfirmed(definition) || definition.Paused || definition.ExecutionAuthorizationId is not { } authorization ||
                await retirement.IsRevisionRetiredAsync(definition.Revision, ct) is not false ||
                await retirement.IsExecutionRetiredAsync(authorization, ct) is not false ||
                await members.FindMemberByAccountAsync(definition.HouseholdId, definition.OwnerAccountId, ct) is not { } member ||
                member.Id != definition.MemberId || !MatchesDisclosure(member, definition) ||
                await access.GetFamilyIdForUserAsync(definition.OwnerAccountId, ct) != definition.HouseholdId)
                return null;

            return await queue.ReadOpenHouseholdExecutionAsync(definition.HouseholdId, ct);
        }

        private async Task<CallStatus> CheckForReadAsync(Caller caller, PersonalAgentDraft definition, CancellationToken ct)
        {
            if (await CurrentAsync(ct) != caller || !await CanReadAsync(caller, definition, ct)) return CallStatus.NotFound;
            return await RetirementStatusAsync(definition.Id, ct);
        }

        private async Task<CallStatus> CheckOwnerAsync(Caller caller, PersonalAgentDraft? definition, CancellationToken ct)
        {
            if (definition is null || !Owns(caller, definition) || !MatchesDisclosure(caller.Member, definition) ||
                await CurrentAsync(ct) != caller)
                return CallStatus.NotFound;
            return await RetirementStatusAsync(definition.Id, ct);
        }

        private async Task<CallStatus> RetirementStatusAsync(Guid id, CancellationToken ct) =>
            (await retirement.IsRetiredAsync(id, ct)) switch
            {
                true => CallStatus.NotFound,
                null => CallStatus.Unavailable,
                _ => CallStatus.Ok,
            };

        private async Task<bool> CanReadAsync(Caller caller, PersonalAgentDraft definition, CancellationToken ct) =>
            Owns(caller, definition) ||
            caller.Member is { Role: "Adult", IsManager: true } && definition.DisclosedChildDraft &&
            await members.FindMemberByAccountAsync(caller.Household, definition.OwnerAccountId, ct) is { Role: "Child" } child &&
            child.Id == definition.MemberId &&
            await access.GetFamilyIdForUserAsync(definition.OwnerAccountId, ct) == caller.Household;

        private static bool Owns(Caller caller, PersonalAgentDraft definition) =>
            caller.Account == definition.OwnerAccountId && caller.Member.Id == definition.MemberId;

        private static bool MatchesDisclosure(HouseholdMember member, PersonalAgentDraft definition) =>
            member.Role == (definition.DisclosedChildDraft ? "Child" : "Adult");

        private static bool IsConfirmed(PersonalAgentDraft definition) =>
            definition.ActiveRevision == definition.Revision && definition.ExecutionAuthorizationId is not null;

        private Task<PersonalAgentDraft?> LockOwnedAsync(Caller caller, Guid id, CancellationToken ct) =>
            db.PersonalAgentDrafts.FromSqlInterpolated($"""
                SELECT * FROM platform.personal_agent_drafts WHERE "Id" = {id} AND "HouseholdId" = {caller.Household}
                    AND "OwnerAccountId" = {caller.Account} AND "MemberId" = {caller.Member.Id} FOR UPDATE
                """).SingleOrDefaultAsync(ct);

        private async Task<Caller?> CurrentAsync(CancellationToken ct)
        {
            if (user.UserId is not { } account || await access.GetFamilyIdForUserAsync(account, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, account, ct) is not { Role: "Adult" or "Child" } member)
                return null;
            return new Caller(family, account, member);
        }

        private CallResult<T> Refused<T>() =>
            CallResult<T>.Failed(user.UserId is null ? CallStatus.Unauthorized : CallStatus.Forbidden);
    }
}
