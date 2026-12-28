using System.Text.Json.Nodes;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Integrations.Herd;

public sealed class HerdFamilyIntentPlannerTests
{
    [Fact]
    public void PlannerRegistrationDefaultsOff()
    {
        using var services = new ServiceCollection().AddHerdFamilyIntent(new ConfigurationBuilder().Build()).BuildServiceProvider();
        Assert.Null(services.GetService<ITelegramFamilyActionPlanner>());
    }

    [Fact]
    public async Task MutuallyAuthenticatedWireMatchesGoldenAndRejectsAuthorityAndCorrelationErrors()
    {
        var golden = HerdFamilyIntentLoopback.Golden();
        var expected = golden["request"]!;
        var response = "agendaProposed";
        await using var server = await HerdFamilyIntentLoopback.StartAsync(actual =>
        {
            Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());
            var reply = golden[response is "wrongTurn" or "actorField" ? "agendaProposed" : response]!.DeepClone();
            if (response == "wrongTurn") reply["turnId"] = Guid.NewGuid();
            if (response == "actorField") reply["proposal"]!["arguments"]!["memberId"] = Guid.NewGuid();
            return Task.FromResult(reply);
        });
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedTime(expected["issuedAtUtc"]!.GetValue<DateTimeOffset>()));
        server.Register(services);
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<ITelegramFamilyActionPlanner>();
        var input = new TelegramFamilyActionInput(expected["turnId"]!.GetValue<Guid>(), expected["householdId"]!.GetValue<Guid>(),
            expected["audience"]!["id"]!.GetValue<Guid>(), expected["text"]!.GetValue<string>(), "es",
            new DateOnly(2026, 12, 22), ["shopping.create", "agenda.create"]);
        Assert.Equal(new TelegramFamilyIntent.CreateSelfAgendaEvent("ensayo", new(2026, 12, 22), new(20, 0)), await Plan());
        response = "shoppingProposed";
        Assert.Equal(new TelegramFamilyIntent.CreateShoppingList("Navidad"), await Plan());
        response = "clarify";
        Assert.Equal(new TelegramFamilyIntent.ClarifyTime(new(8, 0), new(20, 0)), await Plan());
        response = "unsupported";
        Assert.IsType<TelegramFamilyIntent.Unsupported>(await Plan());
        response = "unavailable";
        Assert.IsType<TelegramFamilyIntent.Unavailable>(await Plan());
        response = "wrongTurn";
        Assert.IsType<TelegramFamilyIntent.Unavailable>(await Plan());
        response = "actorField";
        Assert.IsType<TelegramFamilyIntent.Unavailable>(await Plan());

        Task<TelegramFamilyIntent> Plan() => client.PlanAsync(input, default);
    }

    [Fact]
    public async Task PurchaseV02MatchesSharedGoldenAndRequiresAnExplicitSet()
    {
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integrations", "Herd",
            "Fixtures", "herd-family-shopping-purchase-v0.2.json")))!;
        var expected = golden["request"]!;
        var reply = golden["result"]!.DeepClone();
        await using var server = await HerdFamilyIntentLoopback.StartAsync(actual =>
        {
            Assert.True(JsonNode.DeepEquals(expected, actual));
            return Task.FromResult(reply);
        });
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedTime(expected["issuedAtUtc"]!.GetValue<DateTimeOffset>()));
        server.Register(services);
        await using var provider = services.BuildServiceProvider();
        var planner = provider.GetRequiredService<ITelegramFamilyActionPlanner>();
        var input = new TelegramFamilyActionInput(expected["turnId"]!.GetValue<Guid>(), expected["householdId"]!.GetValue<Guid>(),
            expected["audience"]!["id"]!.GetValue<Guid>(), expected["text"]!.GetValue<string>(), "es",
            DateOnly.ParseExact(expected["householdDate"]!.GetValue<string>(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture),
            expected["allowedIntents"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray(),
            expected["hasCurrentShoppingList"]!.GetValue<bool>());
        var purchase = Assert.IsType<TelegramFamilyIntent.PurchaseShoppingProducts>(await planner.PlanAsync(input, default));
        Assert.Equal("leche", Assert.Single(purchase.Items));
        reply["proposal"]!["arguments"]!["purchased"] = false;
        Assert.IsType<TelegramFamilyIntent.Unavailable>(await planner.PlanAsync(input, default));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
