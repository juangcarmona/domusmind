namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Calendar read use cases other modules request, each with its own household authorization.</summary>
public interface ICalendarQueries
{
    Task<FamilyTimelineResponse> GetFamilyTimelineAsync(Guid familyId, DateOnly? from, DateOnly? to,
        Guid requestedByUserId, CancellationToken cancellationToken);

    Task<MemberAgendaResponse> GetMemberAgendaAsync(Guid familyId, Guid memberId, string? from, string? to,
        Guid requestedByUserId, CancellationToken cancellationToken, bool includeGoogleCalendarEntries = true);

    Task<FamilyPlansResponse> GetFamilyPlansAsync(Guid familyId, Guid? memberId, DateOnly? from, DateOnly? to,
        Guid requestedByUserId, CancellationToken cancellationToken);
}
