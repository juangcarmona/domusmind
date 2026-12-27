using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Private definition drafts under UC-CREATE-PERSONAL-AGENT. A draft grants no work admission.</summary>
public static class PersonalAgentDrafts
{
    public static async Task<IResult> ListAsync(IQueryDispatcher queries, CancellationToken ct) =>
        (await queries.Dispatch(new List(), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> CreateAsync(ICommandDispatcher commands, SavePersonalAgentDraft input, CancellationToken ct) =>
        (await commands.Dispatch(new Create(input), ct)).ToHttp(value => Results.Json(value, statusCode: StatusCodes.Status201Created));

    public static async Task<IResult> ChangeAsync(ICommandDispatcher commands, Guid id, SavePersonalAgentDraft input, CancellationToken ct) =>
        (await commands.Dispatch(new Change(id, input), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> RemoveAsync(ICommandDispatcher commands, Guid id, Guid revision, CancellationToken ct) =>
        (await commands.Dispatch(new Remove(id, revision), ct)).ToHttp(_ => Results.NoContent());

    internal static void AddHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<List, CallResult<PersonalAgentDraftList>>, Handler>();
        services.AddScoped<ICommandHandler<Create, CallResult<PersonalAgentDraftView>>, Handler>();
        services.AddScoped<ICommandHandler<Change, CallResult<PersonalAgentDraftView>>, Handler>();
        services.AddScoped<ICommandHandler<Remove, CallResult<bool>>, Handler>();
    }

    private sealed record List : IQuery<CallResult<PersonalAgentDraftList>>;
    private sealed record Create(SavePersonalAgentDraft Input) : ICommand<CallResult<PersonalAgentDraftView>>;
    private sealed record Change(Guid Id, SavePersonalAgentDraft Input) : ICommand<CallResult<PersonalAgentDraftView>>;
    private sealed record Remove(Guid Id, Guid Revision) : ICommand<CallResult<bool>>;
    private sealed record Caller(Guid Household, Guid Account, HouseholdMember Member);

    private sealed class Handler(PlatformDbContext db, ICurrentUser user, IUserFamilyAccessReader access, IHouseholdReader household)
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
            if (await CurrentAsync(ct) is not { } current || current != caller)
                return Refused<PersonalAgentDraftList>();

            var currentChildren = await ChildrenAsync(current, ct);
            var result = new List<PersonalAgentDraftView>();
            foreach (var row in rows)
            {
                if (row.OwnerAccountId == caller.Account && row.MemberId == caller.Member.Id)
                    result.Add(View(row, true));
                else if (row.DisclosedChildDraft && currentChildren.TryGetValue(row.OwnerAccountId, out var child) &&
                         child.Id == row.MemberId)
                    result.Add(View(row, false, child.DisplayName));
            }

            return CallResult<PersonalAgentDraftList>.Ok(new(caller.Member.Role == "Child", result));
        }

        public async Task<CallResult<PersonalAgentDraftView>> Handle(Create command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentDraftView>();
            if (!Valid(command.Input, caller) || command.Input.Revision is not null)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Invalid);

            var draft = new PersonalAgentDraft
            {
                Id = Guid.NewGuid(), HouseholdId = caller.Household, MemberId = caller.Member.Id,
                OwnerAccountId = caller.Account, DisclosedChildDraft = caller.Member.Role == "Child",
                Name = command.Input.Name!.Trim(), Purpose = command.Input.Purpose!.Trim(), Revision = Guid.NewGuid()
            };
            db.PersonalAgentDrafts.Add(draft);
            await db.SaveChangesAsync(ct);
            return CallResult<PersonalAgentDraftView>.Ok(View(draft, true));
        }

        public async Task<CallResult<PersonalAgentDraftView>> Handle(Change command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<PersonalAgentDraftView>();
            if (await FindOwnedAsync(caller, command.Id, ct) is not { } draft)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.NotFound);
            if (!Valid(command.Input, caller) || command.Input.Revision is null)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Invalid);
            if (draft.Revision != command.Input.Revision)
                return CallResult<PersonalAgentDraftView>.Failed(CallStatus.Conflict);

            draft.Name = command.Input.Name!.Trim();
            draft.Purpose = command.Input.Purpose!.Trim();
            draft.Revision = Guid.NewGuid();
            return await SaveAsync(View(draft, true), ct);
        }

        public async Task<CallResult<bool>> Handle(Remove command, CancellationToken ct)
        {
            if (await CurrentAsync(ct) is not { } caller) return Refused<bool>();
            if (await FindOwnedAsync(caller, command.Id, ct) is not { } draft)
                return CallResult<bool>.Failed(CallStatus.NotFound);
            if (draft.Revision != command.Revision) return CallResult<bool>.Failed(CallStatus.Conflict);

            db.PersonalAgentDrafts.Remove(draft);
            return await SaveAsync(true, ct);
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

        private Task<PersonalAgentDraft?> FindOwnedAsync(Caller caller, Guid id, CancellationToken ct) =>
            db.PersonalAgentDrafts.SingleOrDefaultAsync(d => d.Id == id && d.HouseholdId == caller.Household &&
                d.MemberId == caller.Member.Id && d.OwnerAccountId == caller.Account, ct);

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

        private static bool Valid(SavePersonalAgentDraft input, Caller caller) =>
            input.Name?.Trim() is { Length: > 0 and <= 80 } &&
            input.Purpose?.Trim() is { Length: > 0 and <= 1000 } &&
            (caller.Member.Role != "Child" || input.AcknowledgedChildDisclosure);

        private static PersonalAgentDraftView View(PersonalAgentDraft draft, bool canEdit, string? ownerName = null) =>
            new(draft.Id, draft.Name, draft.Purpose, draft.Revision, canEdit, ownerName);

        private CallResult<T> Refused<T>() =>
            CallResult<T>.Failed(user.UserId is null ? CallStatus.Unauthorized : CallStatus.Forbidden);
    }
}
