using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed class PersistedHomeReadingTests
{
    private static readonly HomeCaller Caller = new(Guid.Parse("00000000-0000-0000-0000-00000000f001"), Guid.Parse("00000000-0000-0000-0000-00000000a001"));

    [Fact]
    public async Task Read_returns_exact_source_and_age_from_persisted_classification()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var observed = fixture.Time.GetUtcNow().AddMinutes(-42);
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
            new HomeObservation("21", "°C", entity, observed)), new Grant(), fixture.Time);

        var result = await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None);

        Assert.Equal(HomeReadStatus.Available, result.Status);
        Assert.Equal("sensor.kitchen_temperature", result.Source);
        Assert.Equal(TimeSpan.FromMinutes(42), result.Age);
    }

    [Fact]
    public async Task Revocation_during_read_withholds_result()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
        {
            using var db = fixture.Fresh();
            var current = db.HomeAssistantConnections.Single(x => x.Id == home.Id);
            current.SetEnabled(false);
            db.SaveChanges();
            return new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow());
        }), new Grant(), fixture.Time);

        Assert.Equal(HomeReadStatus.Unavailable, (await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Multiple_matches_and_denied_member_never_call_adapter()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var first = Ready(Guid.NewGuid(), "sensor.first");
        var second = Ready(Guid.NewGuid(), "sensor.second");
        fixture.Db.HomeAssistantConnections.AddRange(first, second);
        await fixture.Db.SaveChangesAsync();
        var calls = 0;
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
        {
            calls++;
            return new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow());
        }), new Grant(false), fixture.Time);
        Assert.Equal(HomeReadStatus.Unavailable, (await service.ReadAsync(Caller, first.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Duplicate_rooms_across_homes_are_ambiguous()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        fixture.Db.HomeAssistantConnections.AddRange(Ready(Guid.NewGuid(), "sensor.first"), Ready(Guid.NewGuid(), "sensor.second"));
        await fixture.Db.SaveChangesAsync();
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, _) => throw new InvalidOperationException("Adapter must not run")), new Grant(), fixture.Time);
        Assert.Equal(HomeReadStatus.Ambiguous, (await service.ReadAsync(Caller, null, "Kitchen", "temperature", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Changed_grant_or_substituted_source_withholds_result()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var grant = new RevokingGrant();
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
            new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow())), grant, fixture.Time);
        Assert.Equal(HomeReadStatus.Unavailable, (await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
        var wrongSource = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, _) =>
            new HomeObservation("21", "°C", "sensor.other", fixture.Time.GetUtcNow())), new Grant(), fixture.Time);
        Assert.Equal(HomeReadStatus.Unavailable, (await wrongSource.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Unreachable_source_and_future_observation_have_no_reading()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "person.alex");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var unreachable = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, _) => throw new HttpRequestException()), new Grant(), fixture.Time);
        Assert.Equal(HomeReadStatus.Unavailable, (await unreachable.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
        var future = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
            new HomeObservation("home", null, entity, fixture.Time.GetUtcNow().AddMinutes(1))), new Grant(), fixture.Time);
        Assert.Equal(HomeReadStatus.Unavailable, (await future.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Home_not_opened_by_a_manager_is_not_readable()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        home.CloseToFamily();
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
            new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow())), new Grant(), fixture.Time);

        var result = await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None);

        Assert.Equal(HomeReadStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task Closing_the_home_during_a_read_withholds_the_result()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var service = new PersistedHomeReadingService(fixture.Fresh, new Adapter((_, entity) =>
        {
            using var db = fixture.Fresh();
            db.HomeAssistantConnections.Single(x => x.Id == home.Id).CloseToFamily();
            db.SaveChanges();
            return new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow());
        }), new Grant(), fixture.Time);

        var result = await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None);

        Assert.Equal(HomeReadStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task A_review_of_the_old_transport_does_not_authorize_the_current_transport()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var reads = 0;
        var adapter = new Adapter((_, entity) =>
        {
            reads++;
            return new HomeObservation("21", "°C", entity, fixture.Time.GetUtcNow());
        }, HomeOperatorChanges.ReadStateDefinition);
        var service = new PersistedHomeReadingService(fixture.Fresh, adapter, new Grant(), fixture.Time);

        var unavailable = await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Unavailable, unavailable.Status);
        Assert.Equal(0, reads);

        home.ObserveOperation("read-state", HomeOperatorChanges.ReadStateDefinition, verified: true);
        home.ReviewOperation("read-state", HomeOperatorChanges.ReadStateDefinition);
        await fixture.Db.SaveChangesAsync();
        var verified = await service.ReadAsync(Caller, home.HomeId, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Available, verified.Status);
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task Opening_state_survives_reload()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = Ready(Guid.NewGuid(), "sensor.kitchen_temperature");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        await using var db = fixture.Fresh();
        Assert.True(db.HomeAssistantConnections.Single(x => x.Id == home.Id).OpenedToFamily);
    }

    private static HomeAssistantConnection Ready(Guid homeId, string entityId)
    {
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), homeId, "Example home");
        home.SetConfigured(true);
        home.SetEnabled(true);
        home.ObserveOperation("read-state", "v1", true);
        home.ReviewOperation("read-state", "v1");
        home.ObserveEntity(entityId);
        home.ClassifyEntity(entityId, "Kitchen", "temperature", false);
        home.AssignToFamily(Caller.FamilyId);
        home.OpenToFamily(Caller.FamilyId, Guid.NewGuid(), DateTimeOffset.UtcNow);
        return home;
    }

    private sealed class Grant(bool allowed = true) : IHomeMemberReadGrant
    {
        public Task<bool> IsAllowedAsync(HomeCaller caller, Guid homeId, CancellationToken cancellationToken) => Task.FromResult(allowed);
    }

    private sealed class RevokingGrant : IHomeMemberReadGrant
    {
        private int checks;
        public Task<bool> IsAllowedAsync(HomeCaller caller, Guid homeId, CancellationToken cancellationToken) => Task.FromResult(++checks == 1);
    }

    private sealed class Adapter(Func<Guid, string, HomeObservation?> read, string? definition = null) : IHomeReadingAdapter
    {
        public string? RequiredDefinition => definition;
        public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken) => Task.FromResult(read(connectionId, entityId));
    }
}
