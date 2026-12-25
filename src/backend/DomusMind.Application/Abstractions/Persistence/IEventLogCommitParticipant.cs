using System.Data.Common;
using DomusMind.Domain.Abstractions;

namespace DomusMind.Application.Abstractions.Persistence;

/// <summary>Persists a module aggregate on the event log's connection and transaction.</summary>
public interface IEventLogCommitParticipant
{
    bool Owns(IAggregateRoot aggregate);

    Task SaveAsync(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken);
}
