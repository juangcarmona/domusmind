using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace DomusMind.Platform.Tests;

/// <summary>A service provider built through the real module registration, over an emptied work_items table.</summary>
internal sealed class PlatformHarness : IAsyncDisposable
{
    private PlatformHarness(ServiceProvider provider, string connectionString, FakeTimeProvider? fake, HouseholdAccess households)
    {
        Provider = provider;
        ConnectionString = connectionString;
        Fake = fake;
        HouseholdAssignments = households.Assignments;
    }

    public ServiceProvider Provider { get; }
    public string ConnectionString { get; }
    public IDictionary<Guid, Guid> HouseholdAssignments { get; }

    /// <summary>The controllable clock, or null when the harness runs on the system clock.</summary>
    public FakeTimeProvider? Fake { get; }

    public TimeProvider Clock => Provider.GetRequiredService<TimeProvider>();

    public static async Task<PlatformHarness> CreateAsync(PlatformDatabase database, bool fakeClock = false, Action<WorkQueueOptions>? configure = null, Action<AgentBudgetOptions>? budget = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = database.ConnectionString })
            .Build();
        var fake = fakeClock ? new FakeTimeProvider(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero)) : null;
        var services = new ServiceCollection();
        var households = new HouseholdAccess();
        services.AddSingleton<IUserFamilyAccessReader>(households);
        services.AddSingleton<IHouseholdReader>(households);
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        if (fake is not null) services.AddSingleton<TimeProvider>(fake);
        services.AddPlatformModule(configuration);
        services.PostConfigure<WorkQueueOptions>(o => configure?.Invoke(o));
        services.PostConfigure<AgentBudgetOptions>(o => budget?.Invoke(o));
        var provider = services.BuildServiceProvider();

        await PlatformModule.MigratePlatformAsync(provider, CancellationToken.None);
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var truncate = new NpgsqlCommand("TRUNCATE platform.work_items CASCADE", connection);
        await truncate.ExecuteNonQueryAsync();
        return new PlatformHarness(provider, database.ConnectionString, fake, households);
    }

    public WorkQueueOptions Options => Provider.GetRequiredService<IOptions<WorkQueueOptions>>().Value;

    public IServiceScope Scope() => Provider.CreateScope();

    /// <summary>Runs one queue operation in its own scope, as each request or worker iteration would.</summary>
    public async Task<T> WithQueueAsync<T>(Func<WorkQueue, Task<T>> action)
    {
        using var scope = Provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<WorkQueue>());
    }

    public Task<WorkItemId> EnqueueAsync(string? key = null, TimeSpan? deadlineIn = null, int maxAttempts = 3, string payload = """{"text":"Water the plants"}""", string agent = "owl") =>
        WithQueueAsync(q => q.EnqueueAsync(new EnqueueRequest(
            "agent-request", agent, payload, key ?? Guid.NewGuid().ToString("N"),
            Clock.GetUtcNow() + (deadlineIn ?? TimeSpan.FromSeconds(90)), maxAttempts), CancellationToken.None));

    public Task<WorkLease?> ClaimAsync(string by = "host-1") => WithQueueAsync(q => q.ClaimAsync(by, CancellationToken.None));

    public Task<WorkItem?> GetAsync(WorkItemId id) => WithQueueAsync(q => q.GetAsync(id, CancellationToken.None));

    public Task<ReapResult> ReapAsync() => WithQueueAsync(q => q.ReapAsync(CancellationToken.None));

    public async ValueTask DisposeAsync()
    {
        await Provider.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
    }

    private sealed class HouseholdAccess : IUserFamilyAccessReader, IHouseholdReader
    {
        public Dictionary<Guid, Guid> Assignments { get; } = [];

        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Assignments.TryGetValue(userId, out var family) ? (Guid?)family : null);

        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(Assignments.Where(pair => pair.Value == familyId)
                .Select(pair => Member(pair.Key)).ToArray());

        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.TryGetValue(userId, out var family) && family == familyId ? Member(userId) : null);

        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.ContainsKey(userId) ? Member(userId) : null);

        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
            FindMemberByAccountAsync(familyId, memberId, cancellationToken);

        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken) =>
            FindMemberByAccountAsync(memberId, cancellationToken);

        public async Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
            await FindMemberAsync(familyId, memberId, cancellationToken) is not null;

        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<HouseholdSettings?>(null);

        private static HouseholdMember Member(Guid account) => new(account, "Fixture member", "Fixture member", account, "Adult", false);

    }
}
