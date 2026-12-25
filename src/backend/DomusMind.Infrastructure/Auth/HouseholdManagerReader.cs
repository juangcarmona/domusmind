using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Persistence;

namespace DomusMind.Infrastructure.Auth;

public sealed class HouseholdManagerReader(DomusMindDbContext db) : IHouseholdManagers
{
    public Task<bool> IsManagerAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _ = db;
        throw new NotImplementedException();
    }
}
