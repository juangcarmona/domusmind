using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class SetCalendarEntrySharing
{
    internal sealed record Command(Guid FamilyId, Guid MemberId, Guid ConnectionId, Guid EntryId,
        CalendarSharingRequest Request, Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler(CalendarDbContext db, IFamilyAuthorizationService authorization, IHouseholdReader household)
        : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            if (command.Request.ShareWithHousehold is not null)
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Audience is configurable on the calendar feed.");
            var (mode, label) = CalendarSharingOwnership.Validate(command.Request, allowInherit: true);
            var connection = await CalendarSharingOwnership.GetAsync(db, authorization, household, command.FamilyId,
                command.MemberId, command.ConnectionId, command.RequestedByUserId, cancellationToken);
            var entry = await db.Set<ExternalCalendarEntry>().FirstOrDefaultAsync(e => e.Id == command.EntryId &&
                e.ConnectionId == connection.Id.Value && !e.IsDeleted, cancellationToken)
                ?? throw new CalendarException(CalendarErrorCode.EventNotFound, "Calendar entry not found.");
            if (!connection.Feeds.Any(f => f.Id == entry.FeedId))
                throw new CalendarException(CalendarErrorCode.EventNotFound, "Calendar entry not found.");
            entry.SharingOverrideMode = mode == "inherit" ? null : mode;
            entry.SharingOverrideLabel = label;
            entry.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
