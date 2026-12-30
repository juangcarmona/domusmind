using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.DependencyInjection;
using DomusMind.Modules.Family;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Tests.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

// Synthetic-only process probe. No real Telegram transport is registered.
if (args[0] == "prepare")
{
    var fixture = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
    var harness = await TelegramAnswerHarness.CreateAsync(fixture);
    await harness.Mention("@fixture_bot ¿Qué toca hoy?");
    await fixture.SummaryAsync();
    await using var opened = fixture.Open();
    var connection = new NpgsqlConnectionStringBuilder(opened.Database.GetDbConnection().ConnectionString);
    var preparedPair = await opened.Set<TelegramPairingRecord>().SingleAsync();
    var preparedJob = await opened.Set<TelegramPublicationJobRecord>().SingleAsync();
    Console.WriteLine(JsonSerializer.Serialize(new { generation = preparedPair.Generation, jobRevision = preparedJob.Revision,
        occurrence = preparedJob.LocalDateFence, database = connection.Database, owner = harness.Lease.OwnerId,
        epoch = harness.Lease.Epoch, cursor = 101, pairing = (await opened.Set<TelegramPairingRecord>().SingleAsync()).Id }));
    return; // Caller owns this synthetic database until its explicit cleanup.
}
var clock = new AdjustableTelegramClock { Now = DateTimeOffset.Parse(args[2]) };
var owner = Guid.Parse(args[1]);
var connectionString = Environment.GetEnvironmentVariable("RECEIVER_PROBE_DB") ?? throw new InvalidOperationException("Missing isolated DB.");
var options = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options;
await using var db = new DomusMindDbContext(options);
var store = new TelegramStreamStore(db, clock, Options.Create(new TelegramOptions { RecoverVerifiedAudienceAfterRestart = true }));
if (args[0] == "acquire")
{
    var lease = await store.AcquireAsync(TelegramDatabaseFixture.BotId, owner, default);
    Console.WriteLine(JsonSerializer.Serialize(new { acquired = lease is not null, epoch = lease?.Epoch, cursor = lease?.NextOffset }));
}
else if (args[0] == "renew")
    Console.WriteLine(JsonSerializer.Serialize(new { renewed = await store.RenewAsync(TelegramDatabaseFixture.BotId, owner, long.Parse(args[3]), default) }));
else if (args[0] == "resume")
{
    var services = new ServiceCollection();
    services.AddApplication();
    services.AddScoped(_ => new DomusMindDbContext(options));
    services.AddScoped<IDomusMindDbContext>(p => p.GetRequiredService<DomusMindDbContext>());
    var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:domusmind"] = connectionString }).Build();
    services.AddFamilyModule();
    services.AddFamilyPersistence(configuration);
    services.AddScoped<IFamilyAuthorizationService, FamilyAuthorizationService>();
    services.AddScoped<IAuthUserRepository, AuthUserRepository>();
    services.AddScoped<ICommandDispatcher, CommandDispatcher>();
    services.AddScoped<IQueryDispatcher, QueryDispatcher>();
    services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
    services.AddScoped<TelegramStreamStore>();
    services.AddScoped<ITelegramStreamEvidence>(p => p.GetRequiredService<TelegramStreamStore>());
    services.AddScoped<TelegramUpdateProcessor>();
    services.AddSingleton<ITelegramBotApi>(new FakeTelegramApi());
    services.AddSingleton<IModelsInUse>(new FakeModelsInUse());
    services.AddSingleton<ITelegramPublicLinks>(new FakeTelegramLinks());
    services.AddSingleton<ITelegramSetupHints>(new FakeTelegramSetupHints());
    services.AddSingleton<ITelegramTransientBodies, TelegramTransientBodies>();
    services.AddSingleton<TimeProvider>(clock);
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var epoch = long.Parse(args[3]);
    var context = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
    await TelegramExecutionRetention.RecoverAsync(context, scope.ServiceProvider.GetRequiredService<ITelegramTransientBodies>(),
        TelegramDatabaseFixture.BotId, epoch, default);
    await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
        new(TelegramDatabaseFixture.BotId, "fixture_bot"), owner, epoch, [], default);
    await new TelegramReceiverRecovery(context, scope.ServiceProvider.GetRequiredService<TelegramStreamStore>(),
        scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>(), clock).RevalidateAsync(TelegramDatabaseFixture.BotId, owner, epoch, default);
    context.ChangeTracker.Clear();
    var pairing = await context.Set<TelegramPairingRecord>().SingleAsync();
    var job = await context.Set<TelegramPublicationJobRecord>().SingleAsync();
    var old = await context.Set<TelegramExecutionRecord>().SingleAsync();
    Console.WriteLine(JsonSerializer.Serialize(new { state = pairing.State, generation = pairing.Generation, evidence = pairing.EvidenceEpoch,
        grantCount = await context.Set<TelegramReadGrantRecord>().CountAsync(), jobState = job.State, jobRevision = job.Revision,
        occurrence = job.LocalDateFence, oldState = old.State, oldPayload = old.InputCiphertext is not null }));
}
else if (args[0] == "cleanup")
{
    var connection = new NpgsqlConnectionStringBuilder(connectionString);
    var database = connection.Database ?? "";
    if (!System.Text.RegularExpressions.Regex.IsMatch(database, "^domusmind_t_[a-f0-9]{32}$"))
        throw new InvalidOperationException("Only synthetic fixture databases may be removed.");
    connection.Database = "postgres";
    await using var admin = new NpgsqlConnection(connection.ConnectionString);
    await admin.OpenAsync();
    await using var drop = new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", admin);
    await drop.ExecuteNonQueryAsync();
}
else throw new InvalidOperationException("Unknown probe operation.");
