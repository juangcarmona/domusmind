using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Private definition drafts under UC-CREATE-PERSONAL-AGENT. A draft grants no work admission.</summary>
internal static class PersonalAgentDrafts
{
    internal static void AddHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<List, CallResult<PersonalAgentDraftList>>, Handler>();
        services.AddScoped<ICommandHandler<Create, CallResult<PersonalAgentDraftView>>, Handler>();
        services.AddScoped<ICommandHandler<Change, CallResult<PersonalAgentDraftView>>, Handler>();
        services.AddScoped<ICommandHandler<Remove, CallResult<bool>>, Handler>();
    }

    internal sealed record List : IQuery<CallResult<PersonalAgentDraftList>>;
    internal sealed record Create(SavePersonalAgentDraft Input) : ICommand<CallResult<PersonalAgentDraftView>>;
    internal sealed record Change(Guid Id, SavePersonalAgentDraft Input) : ICommand<CallResult<PersonalAgentDraftView>>;
    internal sealed record Remove(Guid Id, Guid Revision) : ICommand<CallResult<bool>>;
    private sealed record Caller(Guid Household, Guid Account, HouseholdMember Member);

    private sealed class Handler(PlatformDbContext db, ICurrentUser user, IUserFamilyAccessReader access, IHouseholdReader household,
        PersonalAgentRetirement retirement)
        : IQueryHandler<List, CallResult<PersonalAgentDraftList>>,
          ICommandHandler<Create, CallResult<PersonalAgentDraftView>>,
          ICommandHandler<Change, CallResult<PersonalAgentDraftView>>,
          ICommandHandler<Remove, CallResult<bool>>
    {
        public async Task<CallResult<PersonalAgentDraftList>> Handle(List query, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentDraftList>();
            var managed = await ChildrenAsync(caller, ct);
            var childAccounts = managed.Keys.ToArray();
            var rows = await db.PersonalAgentDrafts.AsNoTracking()
                .Where(d => d.HouseholdId == caller.Household &&
                    ((d.OwnerAccountId == caller.Account && d.MemberId == caller.Member.Id) ||
                     (d.DisclosedChildDraft && childAccounts.Contains(d.OwnerAccountId))))
                .OrderBy(d => d.Name).ThenBy(d => d.Id).ToListAsync(ct);
            if (await retirement.ReadAsync(ct) is not { } retired)
                return CallResult<PersonalAgentDraftList>.Failed(CallStatus.Unavailable);
            if (await CurrentAsync(ct) is not { } current || current != caller)
                return Refused<PersonalAgentDraftList>();
            var currentChildren = await ChildrenAsync(current, ct);
            var result = new List<PersonalAgentDraftView>();
            foreach (var row in rows)
            {
                if (retired.Contains(row.Id)) continue;
                if (row.OwnerAccountId == caller.Account && row.MemberId == caller.Member.Id)
                    result.Add(View(row, true));
                else if (row.DisclosedChildDraft && currentChildren.TryGetValue(row.OwnerAccountId, out var child) &&
                         child.Id == row.MemberId)
                    result.Add(View(row, false, child.DisplayName));
            }

            var isChild = caller.Member.Role == "Child";
            return CallResult<PersonalAgentDraftList>.Ok(new(isChild, result, PersonalAgentTypes.List(isChild)));
        }

        public async Task<CallResult<PersonalAgentDraftView>> Handle(Create command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentDraftView>();
            if (Definition(command.Input, caller) is not { } definition || command.Input.Revision is not null)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Invalid);
            if (await retirement.ReadAsync(ct) is null)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Unavailable);

            var draft = new PersonalAgentDraft
            {
                Id = Guid.NewGuid(), HouseholdId = caller.Household, MemberId = caller.Member.Id,
                OwnerAccountId = caller.Account, DisclosedChildDraft = caller.Member.Role == "Child",
                Name = definition.Name, Purpose = definition.Instructions, AgentType = definition.Type, Revision = Guid.NewGuid(),
                Portrait = command.Input.Portrait is "initial" ? null : command.Input.Portrait
            };
            db.PersonalAgentDrafts.Add(draft);
            await db.SaveChangesAsync(ct);
            return CallResult<PersonalAgentDraftView>.Ok(View(draft, true));
        }

        public async Task<CallResult<PersonalAgentDraftView>> Handle(Change command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentDraftView>();
            await using var mutation = await db.Database.BeginTransactionAsync(ct);
            if (await LockOwnedAsync(caller, command.Id, ct) is not { } draft)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.NotFound);
            if (await CurrentAsync(ct) != caller) return Refused<PersonalAgentDraftView>();
            var retired = await retirement.IsRetiredAsync(draft.Id, ct);
            if (retired is null) return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Unavailable);
            if (retired.Value) return CallResult<PersonalAgentDraftView>.Failed(CallStatus.NotFound);
            if (Definition(command.Input, caller, draft.AgentType) is not { } definition || command.Input.Revision is null)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Invalid);
            if (draft.Revision != command.Input.Revision)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Conflict);

            if (draft.Name != definition.Name || draft.Purpose != definition.Instructions || draft.AgentType != definition.Type)
            {
                if (!await retirement.RetireRevisionAsync(draft.Revision, ct))
                    return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Unavailable);

                draft.Name = definition.Name;
                draft.Purpose = definition.Instructions;
                draft.AgentType = definition.Type;
                draft.Revision = Guid.NewGuid();
                draft.ActiveRevision = null;
                draft.ExecutionAuthorizationId = null;
            }

            if (command.Input.Portrait is { } portrait)
                draft.Portrait = portrait is "initial" ? null : portrait;

            var saved = await SaveAsync(View(draft, true), ct);
            if (saved.Status == CallStatus.Ok) await mutation.CommitAsync(ct);
            return saved;
        }

        public async Task<CallResult<bool>> Handle(Remove command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<bool>();
            await using var mutation = await db.Database.BeginTransactionAsync(ct);
            if (await LockOwnedAsync(caller, command.Id, ct) is not { } draft)
                return CallResult<bool>.Failed(CallStatus.NotFound);
            if (await CurrentAsync(ct) != caller) return Refused<bool>();
            if (draft.Revision != command.Revision) return CallResult<bool>.Failed(CallStatus.Conflict);
            if (!await retirement.RetireAsync(draft.Id, ct)) return CallResult<bool>.Failed(CallStatus.Unavailable);

            db.PersonalAgentDrafts.Remove(draft);
            var removed = await SaveAsync(true, ct);
            if (removed.Status == CallStatus.Ok) await mutation.CommitAsync(ct);
            return removed;
        }

        private async Task<Caller?> CurrentAsync(CancellationToken ct)
        {
            if (user.UserId is not { } account || await access.GetFamilyIdForUserAsync(account, ct) is not { } family
                || await household.FindMemberByAccountAsync(family, account, ct) is not { Role: "Adult" or "Child" } member)
                return null;
            return new Caller(family, account, member);
        }

        private async Task<Dictionary<Guid, HouseholdMember>> ChildrenAsync(Caller caller, CancellationToken ct)
        {
            var result = new Dictionary<Guid, HouseholdMember>();
            if (caller.Member is not { Role: "Adult", IsManager: true }) return result;
            foreach (var member in await household.GetMembersAsync(caller.Household, ct) ?? [])
            {
                if (member is { Role: "Child", AuthUserId: { } account } &&
                    await access.GetFamilyIdForUserAsync(account, ct) == caller.Household)
                    result[account] = member;
            }

            return result;
        }

        private Task<PersonalAgentDraft?> LockOwnedAsync(Caller caller, Guid id, CancellationToken ct) =>
            db.PersonalAgentDrafts.FromSqlInterpolated($"""
                SELECT * FROM platform.personal_agent_drafts
                WHERE "Id" = {id} AND "HouseholdId" = {caller.Household}
                    AND "MemberId" = {caller.Member.Id} AND "OwnerAccountId" = {caller.Account}
                FOR UPDATE
                """).SingleOrDefaultAsync(ct);

        private async Task<CallResult<T>> SaveAsync<T>(T value, CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
                return CallResult<T>.Ok(value);
            }
            catch (DbUpdateConcurrencyException)
            {
                return CallResult<T>.Failed(CallStatus.Conflict);
            }
        }

        private sealed record DefinitionInput(string Name, string Instructions, string? Type);

        private static DefinitionInput? Definition(SavePersonalAgentDraft input, Caller caller, string? previousType = null)
        {
            var child = caller.Member.Role == "Child";
            if (child && !input.AcknowledgedChildDisclosure ||
                input.Portrait is not (null or "initial" or "owl" or "beaver" or "elephant" or "squirrel" or "gecko"))
                return null;

            var type = input.AgentType ?? previousType;
            if (PersonalAgentTypes.Find(type, child) is not { } selected)
                return null;

            var name = input.Name?.Trim();
            var instructions = input.Purpose?.Trim();
            if (type is not null)
            {
                if (string.IsNullOrEmpty(name)) name = selected.Name;
                if (string.IsNullOrEmpty(instructions)) instructions = selected.Instructions;
            }

            return name is { Length: > 0 and <= 80 } && instructions is { Length: > 0 and <= 1000 }
                ? new(name, instructions, type) : null;
        }

        private static PersonalAgentDraftView View(PersonalAgentDraft draft, bool canEdit, string? ownerName = null) =>
            new(draft.Id, draft.Name, draft.Purpose, draft.Revision, canEdit, ownerName,
                draft.ActiveRevision == draft.Revision && draft.ExecutionAuthorizationId is not null, draft.Portrait, draft.AgentType);

        private CallResult<T> Refused<T>() =>
            CallResult<T>.Failed(user.UserId is null ? CallStatus.Unauthorized : CallStatus.Forbidden);
    }
}
