using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Reads pending items in active shared shopping lists for a live Squirrel request.</summary>
internal static class ReadAgentShopping
{
    internal sealed record Query(AgentPrincipal Agent) : IQuery<ShoppingReadToolResponse?>;

    private const int ListLimit = 12;
    private const int ItemLimit = 40;

    internal sealed class Handler(IUserFamilyAccessReader households, IHouseholdReader members, IHouseholdListReader lists, WorkQueue queue)
        : IQueryHandler<Query, ShoppingReadToolResponse?>
    {
        public async Task<ShoppingReadToolResponse?> Handle(Query query, CancellationToken ct)
        {
            var member = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(member, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, member, ct) is not { Role: "Adult" })
                return null;

            var headers = await lists.ReadHeadersAsync(family, null, shoppingOnly: true, orderByName: true, ListLimit + 1, ct);
            var selected = headers.Take(ListLimit).ToArray();
            var items = selected.Length == 0 ? [] : await lists.ReadItemsAsync(family, null,
                selected.Select(list => list.Id).ToArray(), shoppingOnly: true, uncheckedOnly: true, ItemLimit + 1, ct);
            if (!await queue.TrackListsAsync(query.Agent.ItemId, query.Agent.Generation, selected.Select(x => x.Id).ToArray(), ct))
                return null;
            if (await households.GetFamilyIdForUserAsync(member, ct) != family
                || await members.FindMemberByAccountAsync(family, member, ct) is not { Role: "Adult" })
                return null;

            return new(selected.Select(list => list.Name).ToArray(),
                items.Take(ItemLimit).Select(item => new ShoppingPendingToolItem(item.ListName, item.Name, item.Quantity)).ToArray(),
                headers.Count > ListLimit || items.Count > ItemLimit);
        }
    }
}
