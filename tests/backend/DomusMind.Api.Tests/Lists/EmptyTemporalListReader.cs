using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Api.Tests;

internal sealed class EmptyTemporalListReader : ITemporalListReader
{
    public Task<IReadOnlyList<TemporalListItem>> ReadAsync(Guid familyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TemporalListItem>>([]);
}
