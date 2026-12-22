using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Integrations.Herd;
using DomusMind.Infrastructure.Integrations.Knowledge;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class HerdTelegramDocumentsLiveFactAttribute : FactAttribute
{
    public HerdTelegramDocumentsLiveFactAttribute()
    {
        if (!OperatingSystem.IsLinux() ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_HERD_DOCUMENTS_GROUP_EXCHANGE")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Requires disposable PostgreSQL and explicit enrollment for a synthetic Herd Telegram group.";
    }
}

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [HerdTelegramDocumentsLiveFact]
    public async Task ConnectedHerdTelegramDocumentAnswerUsesTheEnrolledPairingAndDeliversAnExactCitation()
    {
        if (!OperatingSystem.IsLinux()) return;
        var exchange = Environment.GetEnvironmentVariable("DOMUSMIND_HERD_DOCUMENTS_GROUP_EXCHANGE")!;
        var registered = Path.Combine(exchange, "registered");
        Assert.False(File.Exists(registered), "Start each test with a fresh private exchange directory.");
        using var configuration = new ConfigurationManager();
        configuration.AddEnvironmentVariables();
        configuration["Telegram:DocumentGroupSearchEnabled"] = "true";
        Assert.True(configuration.GetValue<bool>("Yaker:Enabled"));

        await using var clientServices = new ServiceCollection().AddHerdDocumentAnswers(configuration).BuildServiceProvider();
        var observed = new ObservedDocumentHerd(clientServices.GetRequiredService<IHerdDocumentAnswersClient>());
        await using var harness = await ImportHarness.CreateAsync(MenuPdf(), configuration, services =>
        {
            services.AddYakerIntegration(configuration);
            services.AddOptions<TelegramOptions>().Bind(configuration.GetSection("Telegram"));
            services.AddSingleton<ITelegramDocumentAnswerConsent, TelegramDocumentAnswerConsent>();
            services.AddSingleton<IHerdDocumentAnswersClient>(observed);
            services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
            services.AddScoped<TelegramGroupDocumentAnswers>();
        });
        var f = harness.Fixture;
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        await WritePrivateJson(Path.Combine(exchange, "requested.json"), new
        {
            householdId = f.FamilyId, audienceId = pairing.Id, audienceKind = "telegram-group",
            pairingGeneration = pairing.Generation,
        });
        using var enrollmentTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        while (!File.Exists(registered)) await Task.Delay(TimeSpan.FromSeconds(1), enrollmentTimeout.Token);

        const string enrollment = "Telegram:DocumentGroupAnswers";
        configuration[$"{enrollment}:Enabled"] = "true";
        configuration[$"{enrollment}:HouseholdId"] = f.FamilyId.ToString("D");
        configuration[$"{enrollment}:PairingId"] = pairing.Id.ToString("D");
        configuration[$"{enrollment}:PairingGeneration"] = pairing.Generation.ToString(System.Globalization.CultureInfo.InvariantCulture);
        f.Clock.Now = DateTimeOffset.UtcNow;
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddMinutes(2))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));

        await harness.ReceiveAsync("@fixture_bot guarda y permite buscar para la familia: Menú del colegio", 230);
        await harness.ProcessAsync();
        var imported = await db.Set<HouseholdDocument>().Select(document => document.Id).SingleAsync();
        try
        {
            using var indexTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            while (!await IsReady(f, imported, indexTimeout.Token))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), indexTimeout.Token);
                f.Clock.Now = DateTimeOffset.UtcNow;
                await harness.ObserveIndexAsync();
            }

            f.Clock.Now = DateTimeOffset.UtcNow;
            var before = f.Messages.Sent.Count;
            var execution = await harness.Answers.Mention("@fixture_bot ¿Qué dice el comedor del lunes?", 231);
            Assert.True(await harness.Answers.Produce(execution));
            await harness.Answers.Deliver(execution);
            var reply = Assert.Single(f.Messages.Sent.Skip(before));
            Assert.Equal(TelegramDatabaseFixture.ChatId, reply.ChatId);
            Assert.Contains("Herd · Documentos", reply.Text);
            Assert.Contains("lentejas", reply.Text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains($"/documents/{imported.Value:D}?revision=1&page=1", reply.Text);
            Assert.Equal(0, f.Assistant.Calls);
            var input = Assert.Single(observed.Inputs);
            Assert.Equal((f.FamilyId, pairing.Id, HerdDocumentAudienceKind.TelegramGroup),
                (input.HouseholdId, input.AudienceId, input.AudienceKind));
            var result = Assert.IsType<HerdDocumentAnswer>(observed.Result);
            await WritePrivateJson(Path.Combine(exchange, "result.json"), new
            {
                result.ExecutionId, result.Model, documentId = imported.Value, revision = 1, page = 1,
            });
        }
        finally
        {
            await f.Send(new SetDocumentContentIndexCommand(f.FamilyId, f.ManagerId, imported.Value, false));
        }
    }

    [SupportedOSPlatform("linux")]
    private static async Task WritePrivateJson<T>(string path, T data)
    {
        await using var file = new FileStream(path, new FileStreamOptions
        {
            Access = FileAccess.Write, Mode = FileMode.CreateNew,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
        });
        await JsonSerializer.SerializeAsync(file, data, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    private sealed class ObservedDocumentHerd(IHerdDocumentAnswersClient inner) : IHerdDocumentAnswersClient
    {
        public List<HerdDocumentAnswerInput> Inputs { get; } = [];
        public HerdDocumentAnswer? Result { get; private set; }

        public async Task<HerdDocumentAnswer?> AnswerAsync(HerdDocumentAnswerInput input, CancellationToken ct)
        {
            Inputs.Add(input);
            return Result = await inner.AnswerAsync(input, ct);
        }
    }
}
