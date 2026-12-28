using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramOwlContextLiveTests
{
    [HerdFamilyIntentLiveFact]
    [SupportedOSPlatform("linux")]
    public async Task Isolated_Owl_delegates_the_complete_two_list_transcript()
    {
        var exchange = Environment.GetEnvironmentVariable("DOMUSMIND_HERD_FAMILY_INTENT_EXCHANGE")!;
        var registered = Path.Combine(exchange, "registered");
        Assert.False(File.Exists(registered));
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        await using var wire = new ServiceCollection().AddHerdFamilyIntent(config).BuildServiceProvider();
        var coordinator = new LoseFirstOwlAcknowledgement(wire.GetRequiredService<ITelegramOwlCoordinator>());
        await using var scenario = await TelegramOwlTranscript.OpenAsync(coordinator);
        var f = scenario.Answers.Fixture;
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        var staging = Path.Combine(exchange, "requested.pending");
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        await using (var request = new FileStream(staging, new FileStreamOptions
        {
            Mode = FileMode.CreateNew, Access = FileAccess.Write,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
        }))
            await JsonSerializer.SerializeAsync(request, new { householdId = f.FamilyId, audienceId = pairing.Id,
                audienceKind = "telegram-group", operation = "owl-turn", protocol = "herd-owl-context/1" }, json);
        File.Move(staging, Path.Combine(exchange, "requested.json"));
        using var wait = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        while (!File.Exists(registered)) await Task.Delay(TimeSpan.FromSeconds(1), wait.Token);

        var committed = await TelegramOwlTranscript.CompleteAsync(scenario);
        Assert.NotNull(coordinator.RetriedReceiptId);
        await File.WriteAllTextAsync(Path.Combine(exchange, "result.json"), JsonSerializer.Serialize(new
        {
            created = 2, added = 4, purchased = 1, pending = new { navidad = 1, weekly = 2 },
            agendaRead = true, selfPlanCreated = true, lostAckRecovered = true, inboxRows = 0, committed,
        }, json));
    }
}
