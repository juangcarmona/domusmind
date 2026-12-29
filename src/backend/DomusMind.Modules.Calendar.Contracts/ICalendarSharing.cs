namespace DomusMind.Modules.Calendar.Contracts;

public interface ICalendarSharing
{
    Task<CalendarEntrySharingResponse> GetEntryAsync(Guid familyId, Guid memberId, Guid entryId,
        Guid userId, CancellationToken cancellationToken);
    Task SetFeedAsync(Guid familyId, Guid memberId, Guid connectionId, Guid feedId,
        CalendarSharingRequest request, Guid userId, CancellationToken cancellationToken);
    Task SetEntryAsync(Guid familyId, Guid memberId, Guid connectionId, Guid entryId,
        CalendarSharingRequest request, Guid userId, CancellationToken cancellationToken);
}
