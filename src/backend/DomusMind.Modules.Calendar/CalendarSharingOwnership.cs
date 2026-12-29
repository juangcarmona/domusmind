using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class CalendarSharingOwnership
{
    internal static async Task<ExternalCalendarConnection> GetAsync(CalendarDbContext db,
        IFamilyAuthorizationService authorization, IHouseholdReader household,
        Guid familyId, Guid memberId, Guid connectionId, Guid userId, CancellationToken ct)
    {
        await EnsureOwnerAsync(authorization, household, familyId, memberId, userId, ct);
        var family = FamilyId.From(familyId);
        var member = MemberId.From(memberId);
        var id = ExternalCalendarConnectionId.From(connectionId);
        return await db.Set<ExternalCalendarConnection>().Include(c => c.Feeds)
            .FirstOrDefaultAsync(c => c.Id == id && c.FamilyId == family && c.MemberId == member &&
                c.Status != ExternalCalendarConnectionStatus.Disconnected, ct)
            ?? throw new CalendarException(CalendarErrorCode.ConnectionNotFound, "Connection not found.");
    }

    internal static async Task EnsureOwnerAsync(IFamilyAuthorizationService authorization, IHouseholdReader household,
        Guid familyId, Guid memberId, Guid userId, CancellationToken ct)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, ct) ||
            (await household.FindMemberByAccountAsync(familyId, userId, ct))?.Id != memberId)
            throw new CalendarException(CalendarErrorCode.AccessDenied, "Only the calendar owner can manage this connection.");
    }

    internal static (string Mode, string? Label) Validate(CalendarSharingRequest request, bool allowInherit)
    {
        if (request.Mode == "full" || (allowInherit && request.Mode == "inherit"))
        {
            if (request.Label is not null)
                throw new CalendarException(CalendarErrorCode.InvalidInput, "This sharing mode does not take a label.");
            return (request.Mode, null);
        }
        if (request.Mode == "label" && !string.IsNullOrWhiteSpace(request.Label) && request.Label.Trim().Length <= 120)
            return ("label", request.Label.Trim());
        throw new CalendarException(CalendarErrorCode.InvalidInput, "Choose full detail or a non-empty sharing label of at most 120 characters.");
    }
}
