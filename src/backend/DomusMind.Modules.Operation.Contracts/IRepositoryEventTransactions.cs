using System.Data.Common;

namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Infrastructure supplies the event-log transaction; Operation enlists its own context without accessing core tables.</summary>
public interface IRepositoryEventTransactions
{
    Task<IRepositoryEventTransaction> BeginAsync(Guid preparationId, CancellationToken ct);
}
public interface IRepositoryEventTransaction : IAsyncDisposable
{
    DbConnection Connection { get; }
    DbTransaction Transaction { get; }
    Task CommitAsync(CancellationToken ct);
}
