using System.Data.Common;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.MealPlanning.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Modules.MealPlanning.Persistence;

/// <summary>Saves Meal Planning aggregates on the connection and transaction that carry the core event log.</summary>
internal sealed class MealPlanningEventCommitParticipant(MealPlanningDbContext db) : IEventLogCommitParticipant
{
    public bool Owns(IAggregateRoot aggregate) => aggregate is MealPlan or Recipe or WeeklyTemplate;

    public async Task SaveAsync(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken)
    {
        var current = db.Database.CurrentTransaction?.GetDbTransaction();
        if (!ReferenceEquals(current, transaction))
        {
            // A later unit of work in the same scope: drop the finished transaction, then join the new one.
            if (current is not null) await db.Database.UseTransactionAsync(null, cancellationToken);
            if (!ReferenceEquals(db.Database.GetDbConnection(), connection))
                db.Database.SetDbConnection(connection, contextOwnsConnection: false);
            await db.Database.UseTransactionAsync(transaction, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
