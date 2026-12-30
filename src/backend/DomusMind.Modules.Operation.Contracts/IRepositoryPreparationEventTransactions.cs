using System.Data.Common;

namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Infrastructure supplies the event-log transaction; Operation enlists its own context without accessing core tables.</summary>
public interface IRepositoryPreparationEventTransactions
{
    Task<IRepositoryPreparationEventTransaction> BeginAsync(Guid preparationId, CancellationToken ct);
}
public interface IRepositoryPreparationEventTransaction : IAsyncDisposable
{
    DbConnection Connection { get; }
    DbTransaction Transaction { get; }
    Task CommitAsync(CancellationToken ct);
}
