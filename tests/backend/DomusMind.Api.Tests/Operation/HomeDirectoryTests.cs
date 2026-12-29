using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeDirectoryTests
{
    [Fact]
    public async Task Assigned_pending_homes_are_visible_to_the_manager_without_opening_access()
    {
        var pendingId = Guid.NewGuid();
        var pendingHome = Guid.NewGuid();
        var opened = HomeSeed.Ready();
        var other = HomeSeed.Ready(FakeMembers.OtherFamilyId);
        await using var host = await NodeEndpointHost.StartAsync(configure: services =>
        {
            services.AddSingleton<IHomeMembers, FakeMembers>();
            services.Configure<HomeAssistantReadOptions>(options => options.Connections[pendingId.ToString("D")] = new()
            {
                Endpoint = "https://private-home.example.test",
                TokenFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()),
            });
        });
        await using (var db = host.NewContext())
        {
            db.HomeAssistantConnections.AddRange(opened, other);
            await db.SaveChangesAsync();
        }

        await using var scope = host.App.Services.CreateAsyncScope();
        var commands = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
        var queries = scope.ServiceProvider.GetRequiredService<IQueryDispatcher>();
        await commands.Dispatch(new RegisterHomeConnection.Command(pendingId, pendingHome, "Pending home"), CancellationToken.None);
        await commands.Dispatch(new AssignHomeConnection.Command(pendingId, FakeMembers.FamilyId), CancellationToken.None);
        var revision = await scope.ServiceProvider.GetRequiredService<OperationDbContext>().HomeAssistantConnections
            .Where(home => home.Id == pendingId).Select(home => home.Revision).SingleAsync();
        var enable = async () => await commands.Dispatch(new EnableHomeConnection.Command(pendingId, true, revision), CancellationToken.None);
        (await enable.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.HomeConfigurationMissing);

        var manager = await OperationModule.ReadHomeDirectoryAsync(queries, FakeMembers.FamilyId, FakeMembers.ManagerUser, CancellationToken.None);
        manager!.CanManage.Should().BeTrue();
        manager.Homes.Select(home => home.Id).Should().BeEquivalentTo([opened.HomeId, pendingHome]);
        var pending = manager.Homes.Single(home => home.Id == pendingHome);
        pending.Status.Should().Be("disconnected");
        pending.Rooms.Should().BeEmpty();
        pending.HasCameras.Should().BeFalse();

        var adult = await OperationModule.ReadHomeDirectoryAsync(queries, FakeMembers.FamilyId, FakeMembers.AdultUser, CancellationToken.None);
        adult!.CanManage.Should().BeFalse();
        adult.Homes.Should().ContainSingle().Which.Id.Should().Be(opened.HomeId);
        var stranger = await OperationModule.ReadHomeDirectoryAsync(queries, FakeMembers.FamilyId, FakeMembers.StrangerUser, CancellationToken.None);
        stranger.Should().BeNull();
    }
}
