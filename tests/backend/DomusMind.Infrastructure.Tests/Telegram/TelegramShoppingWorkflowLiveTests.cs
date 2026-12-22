using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramShoppingWorkflowLiveTests
{
    [HerdFamilyIntentLiveFact]
    [SupportedOSPlatform("linux")]
    public async Task Isolated_planner_completes_native_shopping_from_disclosure_two()
    {
        var exchange = Environment.GetEnvironmentVariable("DOMUSMIND_HERD_FAMILY_INTENT_EXCHANGE")!;
        var registered = Path.Combine(exchange, "registered");
        Assert.False(File.Exists(registered), "Use a fresh private exchange directory.");
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        await using var wire = new ServiceCollection().AddHerdFamilyIntent(config).BuildServiceProvider();
        var planner = wire.GetRequiredService<ITelegramFamilyActionPlanner>();
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            services.AddSingleton(planner);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false);
        var f = scenario.Answers.Fixture;
        await TelegramShoppingWorkflowPostgreSqlTests.ApprovePreviousDisclosure(f);
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;

        var staging = Path.Combine(exchange, "requested.pending");
        await using (var request = new FileStream(staging, new FileStreamOptions
        {
            Mode = FileMode.CreateNew, Access = FileAccess.Write,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
        }))
            await JsonSerializer.SerializeAsync(request, new { householdId = f.FamilyId, audienceId = pairing.Id,
                audienceKind = "telegram-group", operation = "plan-intent", protocol = "herd-family-intent/0.2" });
        File.Move(staging, Path.Combine(exchange, "requested.json"));
        using var wait = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        while (!File.Exists(registered)) await Task.Delay(TimeSpan.FromSeconds(1), wait.Token);

        await TelegramShoppingWorkflowPostgreSqlTests.CreateAddPurchaseAndReadAsync(scenario);
        var previous = await planner.PlanAsync(new(Guid.NewGuid(), f.FamilyId, pairing.Id,
            "Crea una lista de la compra para Pascua", "es", new(2026, 12, 22), ["shopping.create", "agenda.create"]), default);
        Assert.IsType<TelegramFamilyIntent.CreateShoppingList>(previous);
        await File.WriteAllTextAsync(Path.Combine(exchange, "result.json"),
            JsonSerializer.Serialize(new { created = true, added = 2, purchased = 1, outstanding = 1, legacyProtocol = true }));
    }
}
