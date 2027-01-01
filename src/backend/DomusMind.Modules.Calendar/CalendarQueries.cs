using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

/// <summary>Runs the Calendar read use cases for other modules through the query dispatcher.</summary>
internal sealed class CalendarQueries(IQueryDispatcher queries) : ICalendarQueries
{
    public Task<FamilyTimelineResponse> GetFamilyTimelineAsync(Guid familyId, DateOnly? from, DateOnly? to,
        Guid requestedByUserId, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetFamilyTimeline.Query(familyId, from, to, requestedByUserId), cancellationToken);

    public Task<MemberAgendaResponse> GetMemberAgendaAsync(Guid familyId, Guid memberId, string? from, string? to,
        Guid requestedByUserId, CancellationToken cancellationToken, bool includeGoogleCalendarEntries = true) =>
        queries.Dispatch(new GetMemberAgenda.Query(familyId, memberId, from, to, requestedByUserId,
            includeGoogleCalendarEntries), cancellationToken);

    public Task<FamilyPlansResponse> GetFamilyPlansAsync(Guid familyId, Guid? memberId, DateOnly? from, DateOnly? to,
        Guid requestedByUserId, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetFamilyPlans.Query(familyId, memberId, from, to, requestedByUserId), cancellationToken);
}
