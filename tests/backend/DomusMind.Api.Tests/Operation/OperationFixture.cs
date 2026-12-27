using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

/// <summary>A clock the tests move by hand.</summary>
internal sealed class FakeTime(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset now = start;

    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan by) => now += by;
}

/// <summary>
/// An in-memory Operation store with the capability catalogue seeded, plus helpers that build the states
/// the use cases start from. Every name, fingerprint and token is synthetic.
/// </summary>
internal sealed class OperationFixture : IAsyncDisposable
{
    public const string FingerprintA = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
    public const string FingerprintB = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";

    private readonly DbContextOptions<OperationDbContext> options;

    public FakeTime Time { get; } = new(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero));
    public IOptions<OperationOptions> Options { get; } = Microsoft.Extensions.Options.Options.Create(new OperationOptions());
    public OperationDbContext Db { get; }

    private OperationFixture()
    {
        options = new DbContextOptionsBuilder<OperationDbContext>()
            .UseInMemoryDatabase($"operation-{Guid.NewGuid():N}")
            .Options;
        Db = new OperationDbContext(options);
    }

    public static async Task<OperationFixture> CreateAsync()
    {
        var fixture = new OperationFixture();
        await CapabilitySeeder.SeedAsync(fixture.Db, CancellationToken.None);
        return fixture;
    }

    /// <summary>A second context on the same store, to read what a handler wrote without the first context's cache.</summary>
    public OperationDbContext Fresh() => new(options);

    public async Task<Guid> RegisterAsync(string name = "node-a")
    {
        var response = await new RegisterNode.Handler(Db, Time).Handle(new RegisterNode.Command(name), CancellationToken.None);
        return response.NodeId;
    }

    /// <summary>A registered node that completed enrolment: Enabled, with a bound certificate fingerprint.</summary>
    public async Task<Guid> EnrolledAsync(string name = "node-a", string fingerprint = FingerprintA)
    {
        var id = await RegisterAsync(name);
        var token = await new CreateEnrolmentToken.Handler(Db, Time, Options)
            .Handle(new CreateEnrolmentToken.Command(id), CancellationToken.None);
        await new Enrol.Handler(Db, Time)
            .Handle(new Enrol.Command(token.Token, name, fingerprint), CancellationToken.None);
        return id;
    }

    public async Task GrantAsync(Guid nodeId, string capabilityId, string reviewedBy = "operator")
    {
        var capability = await Db.Capabilities.SingleAsync(c => c.Id == capabilityId);
        await new GrantCapability.Handler(Db, Time).Handle(
            new GrantCapability.Command(nodeId, capabilityId, capability.DefinitionHash, reviewedBy), CancellationToken.None);
    }

    public async Task<Guid> QueueReadingAsync(Guid nodeId, string capabilityId = NodeCatalogue.Uptime, Dictionary<string, string>? arguments = null)
    {
        var response = await new RequestReading.Handler(Db, Time).Handle(
            new RequestReading.Command(nodeId, capabilityId, arguments ?? [], "operator-agent"), CancellationToken.None);
        return response.RequestId;
    }

    /// <summary>Inserts an action request directly. Creating one through a confirmation arrives with the agent paths (slice 5).</summary>
    public async Task<Guid> InsertActionRequestAsync(Guid nodeId)
    {
        var request = new NodeWorkRequest
        {
            Id = Guid.NewGuid(),
            NodeId = nodeId,
            CapabilityId = NodeCatalogue.RestartService,
            ParametersJson = "{\"unit\":\"example.service\"}",
            RequestedBy = "operator-agent",
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            State = RequestState.Queued,
            CreatedAt = Time.GetUtcNow()
        };
        Db.Requests.Add(request);
        await Db.SaveChangesAsync();
        return request.Id;
    }

    public async Task<IReadOnlyList<NodeRequest>> ClaimAsync(Guid nodeId)
    {
        var response = await new ClaimRequests.Handler(Db, Time, Options).Handle(new ClaimRequests.Command(nodeId), CancellationToken.None);
        return response.Requests;
    }

    public Task ReportAsync(Guid nodeId, NodeResult result) =>
        new ReportResult.Handler(Db, Time).Handle(new ReportResult.Command(nodeId, result), CancellationToken.None);

    public static NodeResult ResultFor(NodeRequest request, NodeResultStatus status = NodeResultStatus.Succeeded, DateTimeOffset? observedAt = null,
        Dictionary<string, string>? values = null, string? reason = null) =>
        new(request.RequestId, request.IdempotencyKey, status, reason, values ?? new() { ["seconds"] = "86400" },
            $"node:node-a/{request.CapabilityId}", observedAt ?? new DateTimeOffset(2027, 1, 15, 9, 0, 5, TimeSpan.Zero),
            new PolicyInfo("1", "ab12"));

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}


internal sealed class TestHouseholdProposalAdmission : IHouseholdProposalAdmission
{
    public Func<Guid, bool> IsOpen { get; set; } = _ => true;
    public Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken) =>
        Task.FromResult(IsOpen(householdId));

    public Task<bool> LockDecisionAsync(Guid householdId, System.Data.Common.DbTransaction transaction, CancellationToken cancellationToken) =>
        Task.FromResult(IsOpen(householdId));
}
