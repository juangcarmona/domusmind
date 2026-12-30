using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The Operation side of <see cref="IHomeConversations"/>: Telegram and the Chats agent tool read homes through it (ADR-0023,
/// ADR-0026). The reading service resolves a unique, classified, unrestricted entity of a home opened to the asker's household,
/// reads it through the bounded adapter and checks authority again before releasing the value.
/// </summary>
internal sealed class HomeConversations(Func<OperationDbContext> contextFactory, IHomeReadingAdapter reading, IHomeMembers members, TimeProvider time) : IHomeConversations
{
    private readonly PersistedHomeReadingService reader = new(contextFactory, reading, new FamilyMemberReadGrant(members, contextFactory), time);

    public async Task<HomeReadAnswer> ReadAsync(HomeAsker asker, HomeReadQuestion question, CancellationToken cancellationToken)
    {
        var result = await reader.ReadAsync(new HomeCaller(asker.FamilyId, asker.UserId), null, question.Room, question.Kind, cancellationToken, question.Home, question.EntityId, question.ConnectionId);
        return result.Status switch
        {
            HomeReadStatus.Available => new(HomeReadOutcome.Available, new HomeReading(result.HomeName!, result.Room!, result.Kind!, result.Value!,
                result.Unit, result.Source!, result.ObservedAt!.Value, result.Age!.Value), Disclosure: result.Disclosure),
            HomeReadStatus.Ambiguous => new(HomeReadOutcome.Ambiguous, Homes: result.Homes, Disclosure: result.Disclosure),
            _ => new(HomeReadOutcome.Unavailable, Reason: result.Unreachable ? HomeUnavailableReason.Unreachable : HomeUnavailableReason.NotAvailable,
                Disclosure: result.Disclosure),
        };
    }

    public async Task<bool> IsDisclosureCurrentAsync(HomeAsker asker, IReadOnlyList<HomeReadRevision> disclosure,
        CancellationToken cancellationToken) =>
        await members.FindLinkedAsync(asker.FamilyId, asker.UserId, cancellationToken) is not null &&
        await reader.IsDisclosureCurrentAsync(new HomeCaller(asker.FamilyId, asker.UserId), disclosure, cancellationToken);
}
