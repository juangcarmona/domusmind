using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeActionBatchTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task One_confirmation_covers_the_exact_targets_with_separate_results(bool revoke, bool partial, bool changeDescriptor)
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var home = HomeSeed.Ready();
        home.OpenToFamily(FakeMembers.FamilyId, FakeMembers.ManagerUser, fixture.Time.GetUtcNow(), HomeDisclosure.Revision);
        foreach (var (id, room) in new[] { ("climate.living", "Living room"), ("climate.bedroom", "Bedroom") })
        {
            home.ObserveEntity(id);
            home.ClassifyEntity(id, room, "climate", securityDevice: false);
        }
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();

        var reading = HomeSeed.Simulated(fixture.Time);
        var provider = new BatchProvider(fixture.Time) { Partial = partial };
        var actions = new HomeActions(fixture.Fresh, reading, provider, new FakeMembers(), fixture.Time,
            Options.Create(new HomeActionOptions { ReportAttempts = 1 }), new TestHouseholdProposalAdmission());
        var member = new HomeAsker(FakeMembers.FamilyId, FakeMembers.AdultUser, HomeChannel.Telegram, Guid.NewGuid());
        var arguments = JsonSerializer.SerializeToElement(new { hvac_mode = "heat", temperature = 30 });
        var request = new HomeActionBatchRequest(home.Name,
            [new("climate.living", "climate.set_temperature", arguments, true),
             new("climate.bedroom", "climate.set_temperature", arguments, true)]);

        var offered = await actions.OfferBatchAsync(member, request, CancellationToken.None);
        offered.Status.Should().Be(HomeOfferStatus.Offered);
        var offer = offered.Offer!;
        offer.Description.Should().Contain(home.Name).And.Contain("Living room").And.Contain("Bedroom")
            .And.Contain("temperature=30").And.Contain("temperature=28").And.Contain("hvac_mode=heat");
        provider.Sent.Should().BeEmpty();

        var wrong = member with { UserId = FakeMembers.ManagerUser };
        (await actions.ConfirmAsync(wrong, offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        provider.Sent.Should().BeEmpty();

        if (revoke)
        {
            home.RestrictEntity("climate.bedroom", true);
            await fixture.Db.SaveChangesAsync();
        }
        provider.Changed = changeDescriptor;
        var result = await actions.ConfirmAsync(member, offer.Code, CancellationToken.None);
        if (revoke || changeDescriptor)
        {
            result.Status.Should().Be(revoke ? HomeConfirmStatus.NotSent : HomeConfirmStatus.OfferChanged);
            provider.Sent.Should().BeEmpty();
        }
        else
        {
            provider.Sent.Should().Equal("climate.living", "climate.bedroom");
            result.Targets!.Select(target => target.Status).Should().Equal(HomeConfirmStatus.Done,
                partial ? HomeConfirmStatus.ResultUnknown : HomeConfirmStatus.Done);
        }
        (await actions.ConfirmAsync(member, offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.AlreadyUsed);
        provider.Sent.Should().HaveCount(revoke || changeDescriptor ? 0 : 2);
    }

    private sealed class BatchProvider(TimeProvider time) : IHomeActionAdapter
    {
        internal List<string> Sent { get; } = [];
        internal bool Partial { get; init; }
        internal bool Changed { get; set; }

        public Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken ct) =>
            throw new InvalidOperationException("The legacy transport must not be used.");

        public Task<IReadOnlyList<HomeDeviceAction>> DiscoverAsync(Guid connectionId, string entityId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HomeDeviceAction>>([new("climate.set_temperature",
                new Dictionary<string, HomeActionInput>
                {
                    ["hvac_mode"] = new("choice", Choices: ["heat", "off"]),
                    ["temperature"] = new("number", Minimum: 7, Maximum: Changed ? 25 : entityId == "climate.living" ? 30 : 28),
                }, "C")]);

        public Task<HomeSendResult> SendDiscoveredAsync(Guid connectionId, HomePreparedAction action, CancellationToken ct)
        {
            Sent.Add(action.EntityId);
            if (Partial && action.EntityId == "climate.bedroom")
                throw new HttpRequestException("Simulated lost reply.");
            return Task.FromResult(HomeSendResult.Accepted);
        }

        public Task<HomeReportedState?> ReadDiscoveredResultAsync(Guid connectionId, HomePreparedAction action, DateTimeOffset sentAt, CancellationToken ct) =>
            Task.FromResult<HomeReportedState?>(new("heat", time.GetUtcNow()));
    }
}
