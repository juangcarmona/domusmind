using System.Data.Common;

namespace DomusMind.Application.Abstractions.Security;

public interface IDepartureAccess
{
    Task<int?> ActiveVersionAsync(Guid userId, CancellationToken ct);
    Task<bool> DisableAsync(Guid userId, int version, DbTransaction transaction, CancellationToken ct);
}
