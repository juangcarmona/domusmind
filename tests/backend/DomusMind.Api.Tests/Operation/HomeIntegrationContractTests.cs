using DomusMind.Modules.Operation;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeIntegrationContractTests
{
    [Fact]
    public async Task Revoked_connection_withholds_inflight_read_without_affecting_other_home()
    {
        var first = HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        var second = HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "South home");
        first.Discover("sensor.temperature", "v1");
        first.Review("sensor.temperature", "v1");
        second.Discover("sensor.temperature", "v1");
        second.Review("sensor.temperature", "v1");
        first.Classify("sensor.temperature", "Kitchen", "temperature");
        second.Classify("sensor.temperature", "Kitchen", "temperature");
        first.Enable(); first.Authorize(); first.Verify();
        second.Enable(); second.Authorize(); second.Verify();
        var adapter = new SimulatedHomeAdapter(() => first.Disable());
        var service = new HomeReadingService([first, second], adapter);

        var withheld = await service.ReadAsync(first.HomeId, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Unavailable, withheld.Status);
        var allowed = await service.ReadAsync(second.HomeId, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Available, allowed.Status);
        Assert.Equal("°C", allowed.Unit);
        Assert.Equal("sensor.temperature", allowed.Source);
    }

    [Fact]
    public async Task Unspecified_home_with_duplicate_rooms_is_ambiguous()
    {
        var homes = new[] { HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North"), HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "South") };
        foreach (var home in homes) { home.Discover("sensor.temperature", "v1"); home.Review("sensor.temperature", "v1"); home.Classify("sensor.temperature", "Kitchen", "temperature"); home.Enable(); home.Authorize(); home.Verify(); }
        var result = await new HomeReadingService(homes, new SimulatedHomeAdapter()).ReadAsync(null, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Ambiguous, result.Status);
    }

    [Fact]
    public async Task Changed_operation_and_unclassified_discovery_cannot_be_read()
    {
        var home = HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North");
        home.Discover("sensor.temperature", "v1");
        home.Review("sensor.temperature", "v1");
        home.Enable(); home.Authorize(); home.Verify();
        var service = new HomeReadingService([home], new SimulatedHomeAdapter());
        Assert.Equal(HomeReadStatus.Unavailable, (await service.ReadAsync(home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
        home.Classify("sensor.temperature", "Kitchen", "temperature");
        Assert.Equal(HomeReadStatus.Available, (await service.ReadAsync(home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
        home.Discover("sensor.temperature", "v2");
        Assert.Equal(HomeReadStatus.Unavailable, (await service.ReadAsync(home.HomeId, "Kitchen", "temperature", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task Adapter_cannot_substitute_another_entity()
    {
        var home = HomeConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North");
        home.Discover("sensor.temperature", "v1");
        home.Review("sensor.temperature", "v1");
        home.Classify("sensor.temperature", "Kitchen", "temperature");
        home.Enable(); home.Authorize(); home.Verify();
        var result = await new HomeReadingService([home], new WrongSourceAdapter()).ReadAsync(home.HomeId, "Kitchen", "temperature", CancellationToken.None);
        Assert.Equal(HomeReadStatus.Unavailable, result.Status);
    }

    private sealed class WrongSourceAdapter : IHomeReadingAdapter
    {
        public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken) =>
            Task.FromResult<HomeObservation?>(new HomeObservation("21", "°C", "sensor.other", DateTimeOffset.UtcNow));
    }

    private sealed class SimulatedHomeAdapter(Action? onRead = null) : IHomeReadingAdapter
    {
        public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken)
        {
            onRead?.Invoke();
            return Task.FromResult<HomeObservation?>(new HomeObservation("21", "°C", entityId, DateTimeOffset.Parse("2026-01-01T10:00:00Z")));
        }
    }
}
