using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

internal sealed class CalendarSharing(ICommandDispatcher commands, IQueryDispatcher queries) : ICalendarSharing
{
    public Task<CalendarEntrySharingResponse> GetEntryAsync(Guid familyId, Guid memberId, Guid entryId,
        Guid userId, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetCalendarEntrySharing.Query(familyId, memberId, entryId, userId), cancellationToken);

    public async Task SetFeedAsync(Guid familyId, Guid memberId, Guid connectionId, Guid feedId,
        CalendarSharingRequest request, Guid userId, CancellationToken cancellationToken) =>
        await commands.Dispatch(new SetCalendarFeedSharing.Command(familyId, memberId, connectionId, feedId,
            request, userId), cancellationToken);

    public async Task SetEntryAsync(Guid familyId, Guid memberId, Guid connectionId, Guid entryId,
        CalendarSharingRequest request, Guid userId, CancellationToken cancellationToken) =>
        await commands.Dispatch(new SetCalendarEntrySharing.Command(familyId, memberId, connectionId, entryId,
            request, userId), cancellationToken);
}
