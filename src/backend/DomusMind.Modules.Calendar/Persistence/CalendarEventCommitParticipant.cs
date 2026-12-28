using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar.Persistence;

internal sealed class CalendarEventCommitParticipant(CalendarDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) =>
        aggregate is CalendarEvent or TimelineNote or CalendarSubscription or ExternalCalendarConnection;

    public async Task SaveAsync(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            db.Database.SetDbConnection(connection, contextOwnsConnection: false);
            await db.Database.UseTransactionAsync(transaction, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
