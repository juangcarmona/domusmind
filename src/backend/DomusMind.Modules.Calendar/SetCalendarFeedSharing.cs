using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class SetCalendarFeedSharing
{
    internal sealed record Command(Guid FamilyId, Guid MemberId, Guid ConnectionId, Guid FeedId,
        CalendarSharingRequest Request, Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler(CalendarDbContext db, IFamilyAuthorizationService authorization, IHouseholdReader household)
        : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            var (mode, label) = CalendarSharingOwnership.Validate(command.Request, allowInherit: false);
            var connection = await CalendarSharingOwnership.GetAsync(db, authorization, household, command.FamilyId,
                command.MemberId, command.ConnectionId, command.RequestedByUserId, cancellationToken);
            var feed = connection.Feeds.FirstOrDefault(f => f.Id == command.FeedId)
                ?? throw new CalendarException(CalendarErrorCode.ConnectionNotFound, "Calendar not found.");
            var now = DateTime.UtcNow;
            if (command.Request.ShareWithHousehold is { } share)
            {
                if (connection.Provider != ExternalCalendarProvider.Google)
                    throw new CalendarException(CalendarErrorCode.InvalidInput, "Audience is configurable for Google Calendar feeds.");
                feed.SetHouseholdVisibility(share, now);
            }
            feed.SetDefaultSharingLabel(mode == "full" ? null : label, now);
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
