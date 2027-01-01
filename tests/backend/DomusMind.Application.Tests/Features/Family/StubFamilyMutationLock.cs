using DomusMind.Application.Abstractions.Persistence;

namespace DomusMind.Application.Tests.Features.Family;

internal sealed class StubFamilyMutationLock : IFamilyMutationLock, IFamilyMutationTransaction
{
    public Task<IFamilyMutationTransaction> BeginAsync(Guid familyId, Guid userId, CancellationToken ct) =>
        Task.FromResult<IFamilyMutationTransaction>(this);

    public Task CommitAsync(CancellationToken ct) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
