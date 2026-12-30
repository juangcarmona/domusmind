using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>A catalogue entry as the core reviews it: kind and the argument names it accepts.</summary>
internal sealed record CapabilityDefinition(string Id, CapabilityKind Kind, string[] ArgumentNames, string? ProfileDefinition = null)
{
    /// <summary>SHA-256 over everything a review covers. A different hash means a different thing was reviewed.</summary>
    public string Hash() =>
        OperationHash.Sha256($"{Id}|{Kind}|{string.Join(',', ArgumentNames.Order(StringComparer.Ordinal))}"
            + (ProfileDefinition is null ? string.Empty : $"|{ProfileDefinition}"));
}

/// <summary>Keeps the stored capabilities equal to the closed catalogue of the node protocol. A changed definition gets a new version and hash.</summary>
internal static class CapabilitySeeder
{
    public static IReadOnlyList<CapabilityDefinition> Definitions { get; } =
    [
        .. NodeCatalogue.Readings.Select(id => new CapabilityDefinition(id, CapabilityKind.Reading, [.. NodeCatalogue.ArgumentNames(id)])),
        .. NodeCatalogue.Actions.Select(id => new CapabilityDefinition(id, CapabilityKind.Action, [.. NodeCatalogue.ArgumentNames(id)])),
        new(NodeExecutionProtocol.Profile, CapabilityKind.Execution, [],
            $"linux-x64|{NodeExecutionProtocol.Engine}|{NodeExecutionProtocol.EngineVersion}|{NodeExecutionProtocol.EngineSha256}"
            + $"|image={NodeExecutionProtocol.RuntimeImage}|network=none|model=core-local|cpu={NodeExecutionProtocol.CpuLimit}"
            + $"|memory={NodeExecutionProtocol.MemoryLimitBytes}|pids={NodeExecutionProtocol.ProcessLimit}"
            + $"|home={NodeExecutionProtocol.HomeLimitBytes}|tmp={NodeExecutionProtocol.TemporaryLimitBytes}"
            + $"|runtime={NodeExecutionProtocol.MaximumRuntimeSeconds}|lease={NodeExecutionProtocol.LeaseSeconds}"
            + $"|model-alias={NodeExecutionProtocol.ModelAlias}|completion={NodeExecutionProtocol.MaximumCompletionTokens}|launcher=v1"),
        new(RepositoryPreparationProtocol.Profile, CapabilityKind.Execution, [],
            $"linux-x64|{NodeExecutionProtocol.Engine}|{NodeExecutionProtocol.EngineVersion}|{NodeExecutionProtocol.EngineSha256}"
            + $"|image={RepositoryPreparationProtocol.RuntimeImage}|network=none|model=core-local|cpu={NodeExecutionProtocol.CpuLimit}"
            + $"|memory={NodeExecutionProtocol.MemoryLimitBytes}|pids={NodeExecutionProtocol.ProcessLimit}|runtime={NodeExecutionProtocol.MaximumRuntimeSeconds}"
            + $"|lease={NodeExecutionProtocol.LeaseSeconds}|source-files={RepositoryPreparationProtocol.MaximumFiles}|file-bytes={RepositoryPreparationProtocol.MaximumFileBytes}"
            + $"|workspace-bytes={RepositoryPreparationProtocol.WorkspaceBytes}|inodes={RepositoryPreparationProtocol.WorkspaceInodes}"
            + $"|retained={RepositoryPreparationProtocol.MaximumRetained}|custody=v1|confirmation=exact-preparation|apply=denied"),
        new(RepositoryApplicationProtocol.Profile, CapabilityKind.Execution, [],
            $"linux-x64|operation={RepositoryApplicationProtocol.Operation}|engine=none|model=none|network=none"
            + $"|file-bytes={RepositoryApplicationProtocol.MaximumFileBytes}|runtime={RepositoryApplicationProtocol.MaximumRuntimeSeconds}"
            + $"|delivery={RepositoryApplicationProtocol.DeliverySeconds}|work={RepositoryApplicationProtocol.WorkSeconds}"
            + $"|retained={RepositoryApplicationProtocol.MaximumRetained}|confirmation=exact-artifact|receipt=observed-after-v1|retry=never")
    ];

    public static Task SeedAsync(OperationDbContext db, CancellationToken cancellationToken) =>
        SeedAsync(db, Definitions, cancellationToken);

    public static async Task SeedAsync(OperationDbContext db, IEnumerable<CapabilityDefinition> definitions, CancellationToken cancellationToken)
    {
        var stored = await db.Capabilities.ToDictionaryAsync(c => c.Id, cancellationToken);
        foreach (var definition in definitions)
        {
            var hash = definition.Hash();
            if (!stored.TryGetValue(definition.Id, out var row))
            {
                db.Capabilities.Add(new Capability { Id = definition.Id, Kind = definition.Kind, DefinitionHash = hash, Version = 1 });
            }
            else if (!string.Equals(row.DefinitionHash, hash, StringComparison.Ordinal))
            {
                row.DefinitionHash = hash;
                row.Kind = definition.Kind;
                row.Version++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
