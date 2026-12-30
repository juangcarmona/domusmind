namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Reads imported external calendar entries of household members for the weekly grid.</summary>
public interface ICalendarExternalEntryReader
{
    /// <summary>Entries of the selected feeds of the members' active connections that overlap [start, endExclusive).</summary>
    Task<IReadOnlyList<ExternalCalendarEntryRecord>> GetEntriesAsync(IReadOnlyCollection<Guid> memberIds,
        DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken);

    /// <summary>The members with a connection that has stopped updating, so that an answer can say what it may lack.</summary>
    Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken);
}
