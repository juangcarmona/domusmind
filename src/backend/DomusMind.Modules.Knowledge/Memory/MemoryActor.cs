using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Modules.Knowledge.Memory;

internal sealed record MemoryActor(
    string Name,
    Guid HouseholdId,
    Guid AccountId,
    Func<CancellationToken, Task<string?>> CurrentRole,
    Func<string, string, CancellationToken, Task<bool>> CanReadDocument)
{
    public Task<bool> CanReadSourceAsync(string? module, string? id, string? version, CancellationToken cancellationToken) =>
        module == "documents" ? CanReadDocument(id!, version!, cancellationToken) : Task.FromResult(true);

    public bool IsMember => MemoryActors.IsMember(Name);

    public async Task<bool> IsCurrentAsync(CancellationToken cancellationToken) =>
        await CurrentRole(cancellationToken) is not null;

    public async Task<bool> IsCurrentAdultAsync(CancellationToken cancellationToken) =>
        IsMember && await CurrentRole(cancellationToken) == "Adult";
}
