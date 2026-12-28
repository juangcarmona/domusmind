using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>
/// Compares the source of each entry with the owning module's current version through its contract. An entry whose source changed
/// or was removed is marked to be checked again and stored that way. An owning module that cannot answer, or that has no version
/// contract, leaves the entry unusable for this read without changing what is stored.
/// </summary>
internal sealed class SourceRecheck(KnowledgeDbContext db, IEnumerable<ISourceVersions> versions)
{
    /// <summary>Updates <see cref="MemoryEntry.State"/> of the given entries in place and stores the marks that are certain.</summary>
    public async Task ApplyAsync(IReadOnlyList<MemoryEntry> entries, CancellationToken cancellationToken)
    {
        var answers = new Dictionary<(string Module, string Record), (bool Known, string? Version)>();
        foreach (var entry in entries.Where(e => e.SourceModule is not null && e.State != MemoryEntryStates.CheckAgain))
        {
            var key = (entry.SourceModule!, entry.SourceRecordId!);
            if (!answers.TryGetValue(key, out var answer))
                answers[key] = answer = await AskAsync(key.Item1, key.Item2, cancellationToken);

            if (answer.Known && answer.Version == entry.SourceVersion) continue;

            entry.State = MemoryEntryStates.CheckAgain;
            if (!answer.Known) continue;
            await db.MemoryEntries.Where(e => e.Id == entry.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.State, MemoryEntryStates.CheckAgain), cancellationToken);
        }
    }

    private async Task<(bool Known, string? Version)> AskAsync(string module, string recordId, CancellationToken cancellationToken)
    {
        var source = versions.FirstOrDefault(v => string.Equals(v.OwningModule, module, StringComparison.Ordinal));
        if (source is null) return (false, null);
        try
        {
            return (true, await source.CurrentVersionAsync(recordId, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return (false, null);
        }
    }
}
