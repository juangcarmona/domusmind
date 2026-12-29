using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Handoffs;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;

namespace DomusMind.Knowledge.Tests;

internal sealed class FixedClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset now = start;

    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan by) => now += by;
}

/// <summary>An owning module whose current record versions the test controls. A missing record is a removed record.</summary>
internal sealed class FakeSourceVersions(string owningModule) : ISourceVersions
{
    public Dictionary<string, string> Current { get; } = new(StringComparer.Ordinal);

    public bool Fail { get; set; }

    public string OwningModule => owningModule;

    public Task<string?> CurrentVersionAsync(string recordId, CancellationToken cancellationToken) =>
        Fail
            ? throw new InvalidOperationException("the owning module is down")
            : Task.FromResult(Current.TryGetValue(recordId, out var version) ? version : null);
}

/// <summary>A ledger that only keeps what it is told; reconciliation is tested against the real one in <see cref="RemovalWorld"/>.</summary>
internal sealed class InMemoryLedger : DomusMind.Modules.Removals.Contracts.IRemovalLedger
{
    public List<DomusMind.Modules.Removals.Contracts.RemovalRecord> Records { get; } = [];

    public Task<DomusMind.Modules.Removals.Contracts.RemovalRecord> RecordAsync(DomusMind.Modules.Removals.Contracts.NewRemoval removal, CancellationToken cancellationToken)
    {
        var record = new DomusMind.Modules.Removals.Contracts.RemovalRecord(Records.Count + 1, removal.SourceKind, removal.SourceId, removal.ReasonKind, DateTimeOffset.UtcNow, removal.Retired, removal.MemberId);
        Records.Add(record);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<DomusMind.Modules.Removals.Contracts.RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DomusMind.Modules.Removals.Contracts.RemovalRecord>>([.. Records.Where(r => r.Sequence > afterSequence)]);

    public Task<IReadOnlyList<DomusMind.Modules.Removals.Contracts.RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken) => ReadSinceAsync(0, cancellationToken);
}

internal sealed class FakeAuthority(params Guid[] members) : IMemoryAcceptanceAuthority
{
    public Task<bool> MayAcceptAsync(Guid memberId, CancellationToken cancellationToken) => Task.FromResult(members.Contains(memberId));
}

/// <summary>Memory and handoff services over one migrated database, with a controllable clock and owning module. No embedding model exists here.</summary>
internal sealed class MemoryWorld : IAsyncDisposable
{
    public static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Brian = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly string AliceActor = MemoryActors.Member(Alice);
    public static readonly string BrianActor = MemoryActors.Member(Brian);
    public static readonly string SessionA = MemoryActors.Session(Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a"));
    public static readonly string SessionB = MemoryActors.Session(Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b"));
    public static readonly string SessionC = MemoryActors.Session(Guid.Parse("cccccccc-0000-0000-0000-00000000000c"));

    public static readonly Guid Household = Guid.Parse("dddddddd-0000-0000-0000-000000000001");

    public static MemoryActor Actor(string name, string role = "Adult") =>
        new(name, Household, MemoryActors.IsMember(name) ? Guid.Parse(name["member:".Length..]) : Alice,
            _ => Task.FromResult<string?>(role), (_, _, _) => Task.FromResult(true));

    public required KnowledgeDbContext Db { get; init; }
    public required FixedClock Clock { get; init; }
    public required FakeSourceVersions Agenda { get; init; }
    public required MemoryEntries Entries { get; init; }
    public required MemoryReader Reader { get; init; }
    public required HandoffSender Sender { get; init; }
    public required HandoffReceiver Receiver { get; init; }

    public static async Task<MemoryWorld> CreateAsync(TestServer server)
    {
        var db = await Seed.MigratedAsync(server);
        var clock = new FixedClock(new DateTimeOffset(2026, 6, 1, 9, 0, 0, TimeSpan.Zero));
        var agenda = new FakeSourceVersions("agenda");
        var recheck = new SourceRecheck(db, [agenda]);
        var reader = new MemoryReader(db, recheck, clock, new OpenGate());
        return new MemoryWorld
        {
            Db = db, Clock = clock, Agenda = agenda,
            Entries = new MemoryEntries(db, clock, new FakeAuthority(Alice), recheck, new OpenGate(), new InMemoryLedger()),
            Reader = reader,
            Sender = new HandoffSender(db, clock, new OpenGate()),
            Receiver = new HandoffReceiver(db, recheck, clock, new OpenGate(), reader),
        };
    }

    public DateTimeOffset InDays(int days) => Clock.GetUtcNow().AddDays(days);

    public async Task<MemoryView> RecordAsync(string owner, string type, string audience, string body, int days = 30, MemorySourceRef? source = null)
    {
        var outcome = await Entries.RecordAsync(Actor(owner), new RecordMemoryRequest(type, audience, body, InDays(days), source), CancellationToken.None);
        outcome.IsOk.Should().BeTrue($"recording '{body}' should work, got {outcome.Code}");
        return outcome.Value!;
    }

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}
