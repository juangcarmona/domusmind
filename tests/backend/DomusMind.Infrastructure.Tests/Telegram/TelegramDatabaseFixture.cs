using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.DependencyInjection;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class TelegramPostgreSqlFactAttribute : FactAttribute
{
    public TelegramPostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Set DOMUSMIND_TEST_POSTGRES to run PostgreSQL-backed Telegram tests.";
    }
}

internal sealed class TelegramDatabaseFixture : IAsyncDisposable
{
    public const long BotId = 9000000001;
    public const long ChatId = -1001234567890;
    public const long HumanId = 8000000001;
    private readonly string _admin;
    private readonly string _schema;
    private readonly string _connection;
    public Guid FamilyId { get; } = Guid.NewGuid();
    public Guid ManagerId { get; } = Guid.NewGuid();
    public Guid MemberId { get; } = Guid.NewGuid();
    public Guid ManagerPersonId { get; } = Guid.NewGuid();
    public AdjustableTelegramClock Clock { get; } = new();
    public FakeTelegramApi Bot { get; } = new();
    public FakeTelegramStream Stream { get; } = new();
    public FakeTelegramUpdates Updates { get; } = new();
    public FakeTelegramRoutes Routes { get; } = new();
    public FakeTelegramAssistant Assistant { get; } = new();
    public FakeTelegramMessages Messages { get; } = new();
    public TelegramProcessIdentity Process { get; } = new();
    public TelegramSqlTrace Sql { get; } = new();
    public DbContextOptions<DomusMindDbContext> Options { get; }
    public ServiceProvider Services { get; private set; } = null!;

    private TelegramDatabaseFixture(string admin, string schema, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? interceptor)
    {
        _admin = admin; _schema = schema;
        _connection = new NpgsqlConnectionStringBuilder(admin) { SearchPath = schema }.ConnectionString;
        var options = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(_connection).AddInterceptors(Sql);
        if (interceptor is not null) options.AddInterceptors(interceptor);
        Options = options.Options;
    }

    public static async Task<TelegramDatabaseFixture> CreateAsync(ITelegramUpdates? workerUpdates = null,
        Action<IServiceCollection>? configure = null, bool recoverAfterRestart = false, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? interceptor = null)
    {
        var fixture = new TelegramDatabaseFixture(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!,
            "telegram_" + Guid.NewGuid().ToString("N"), interceptor);
        await using var admin = new NpgsqlConnection(fixture._admin);
        await admin.OpenAsync();
        await using var create = admin.CreateCommand();
        create.CommandText = $"CREATE SCHEMA \"{fixture._schema}\"";
        await create.ExecuteNonQueryAsync();
        await fixture.SeedAsync();
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddScoped(_ => new DomusMindDbContext(fixture.Options));
        services.AddScoped<IDomusMindDbContext>(p => p.GetRequiredService<DomusMindDbContext>());
        services.AddScoped<IFamilyAuthorizationService, FamilyAuthorizationService>();
        services.AddScoped<IAuthUserRepository, AuthUserRepository>();
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
        services.AddScoped<TelegramStreamStore>();
        services.AddScoped<ITelegramAgendaSettingsFence, TelegramLegacyAgendaFence>();
        services.AddScoped<TelegramReceiverRecovery>();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new TelegramOptions
            { RecoverVerifiedAudienceAfterRestart = recoverAfterRestart }));
        services.AddScoped<TelegramUpdateProcessor>();
        services.AddScoped<TelegramExecutionFinalizer>();
        services.AddScoped<TelegramAnswerExecution>();
        services.AddScoped<TelegramPublicationScheduler>();
        services.AddScoped<TelegramResultDelivery>();
        services.AddScoped<TelegramKeyboardRetirement>();
        services.AddSingleton(fixture.Process);
        services.AddSingleton<TelegramSendPacer>();
        fixture.Routes.FamilyId = fixture.FamilyId;
        fixture.Assistant.Routes = fixture.Routes;
        services.AddSingleton<IAssistantProviderRouteStore>(fixture.Routes);
        services.AddSingleton<IChatAssistant>(fixture.Assistant);
        services.AddSingleton<ITelegramMessages>(fixture.Messages);
        services.AddSingleton<ITelegramPublicLinks>(new FakeTelegramLinks());
        services.AddSingleton<ITelegramSetupHints>(new FakeTelegramSetupHints());
        services.AddSingleton<ITelegramTransientBodies, TelegramTransientBodies>();
        services.AddSingleton<ITelegramBotApi>(fixture.Bot);
        if (workerUpdates is null)
            services.AddSingleton<ITelegramStreamEvidence>(fixture.Stream);
        else
            services.AddScoped<ITelegramStreamEvidence>(p => p.GetRequiredService<TelegramStreamStore>());
        services.AddSingleton<ITelegramUpdates>(workerUpdates ?? fixture.Updates);
        services.AddSingleton<TimeProvider>(fixture.Clock);
        configure?.Invoke(services);
        fixture.Services = services.BuildServiceProvider();
        return fixture;
    }

    private async Task SeedAsync()
    {
        await using var db = Open();
        await db.Database.MigrateAsync();
        var now = Clock.GetUtcNow().UtcDateTime;
        db.AuthUsers.AddRange(new AuthUser { UserId = ManagerId, Email = "manager@fixture.invalid",
                PasswordHash = "fixture-not-a-login", CreatedAtUtc = now, MemberId = ManagerPersonId },
            new AuthUser { UserId = MemberId, Email = "member@fixture.invalid",
                PasswordHash = "fixture-not-a-login", CreatedAtUtc = now });
        await db.SaveChangesAsync();
        var family = Family.Create(DomusMind.Domain.Family.FamilyId.From(FamilyId), FamilyName.Create("Telegram fixture"), "es", now);
        family.AddMember(DomusMind.Domain.Family.MemberId.From(ManagerPersonId), MemberName.Create("Manager"),
            MemberRole.Adult, true, null, now, ManagerId);
        family.AddMember(DomusMind.Domain.Family.MemberId.New(), MemberName.Create("Participant"),
            MemberRole.Adult, false, null, now, MemberId);
        db.Families.Add(family);
        db.UserFamilyAccesses.AddRange(new UserFamilyAccess { UserId = ManagerId, FamilyId = FamilyId, GrantedAtUtc = now },
            new UserFamilyAccess { UserId = MemberId, FamilyId = FamilyId, GrantedAtUtc = now });
        await db.SaveChangesAsync();
    }

    public DomusMindDbContext Open() => new(Options);
    public async Task<T> Send<T>(ICommand<T> command)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Dispatch(command);
    }
    public async Task<T> Query<T>(IQuery<T> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IQueryDispatcher>().Dispatch(query);
    }
    public Task<TelegramMutationResult> Pair() => Send(new PairTelegramGroupCommand(FamilyId, ManagerId, ChatId.ToString()));
    public async Task<Guid> Bind(Guid userId, long humanId = HumanId)
    {
        var issued = await Send(new BeginTelegramIdentityCommand(FamilyId, userId));
        Assert.True(await Send(Observation(issued, humanId)));
        return (await Send(new ConfirmTelegramIdentityCommand(FamilyId, userId, issued.ChallengeId))).Id;
    }
    public static ObserveTelegramIdentityCommand Observation(TelegramChallengeIssued issued,
        long humanId = HumanId, long updateId = 1) => new(BotId, ChatId, humanId, updateId,
            issued.Instruction.Split(' ')[^1], true, false, false, false);

    public async ValueTask DisposeAsync()
    {
        if (Services is not null) await Services.DisposeAsync();
        using var pool = new NpgsqlConnection(_connection);
        NpgsqlConnection.ClearPool(pool);
        await using var admin = new NpgsqlConnection(_admin);
        await admin.OpenAsync();
        await using var drop = admin.CreateCommand();
        drop.CommandText = $"DROP SCHEMA \"{_schema}\" CASCADE";
        await drop.ExecuteNonQueryAsync();
    }
}

internal sealed class AdjustableTelegramClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-14T03:00:00Z");
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class FakeTelegramStream : ITelegramStreamEvidence
{
    public TelegramStreamEvidence Snapshot { get; set; } = new(false, 0);
    public Task<TelegramStreamEvidence> ReadAsync(long botId, CancellationToken ct) => Task.FromResult(Snapshot);
}

internal sealed class FakeTelegramApi : ITelegramBotApi
{
    public Action? BeforeCall { get; set; }
    public bool Enabled { get; set; } = true;
    public int Count { get; set; } = 2;
    public bool IsPublic { get; set; }
    public bool IsAdmin { get; set; } = true;
    public bool RestrictedWithoutMembership { get; set; }
    public Func<Task>? DuringCount { get; set; }
    public AsyncObservationBarrier? Barrier { get; set; }
    public Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct)
    { BeforeCall?.Invoke(); return Task.FromResult(new TelegramBotIdentity(TelegramDatabaseFixture.BotId, "fixture_bot")); }
    public Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct)
        => Task.FromResult(new TelegramChatIdentity(chatId, "supergroup", "Private fixture", IsPublic, false, false));
    public async Task<int> GetMemberCountAsync(long chatId, CancellationToken ct)
    {
        if (DuringCount is not null) await DuringCount();
        return Count;
    }
    public async Task<TelegramChatMember> GetMemberAsync(long chatId, long userId, CancellationToken ct)
    {
        BeforeCall?.Invoke();
        if (Barrier is not null && userId == TelegramDatabaseFixture.BotId) await Barrier.WaitAsync(ct);
        return userId == TelegramDatabaseFixture.BotId
            ? new(userId, true, IsAdmin ? "administrator" : "member")
            : new(userId, false, RestrictedWithoutMembership ? "restricted" : "member",
                RestrictedWithoutMembership ? false : null);
    }
}

internal sealed class AsyncObservationBarrier
{
    private int _arrived;
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public async Task WaitAsync(CancellationToken ct)
    {
        if (Interlocked.Increment(ref _arrived) == 2) _release.TrySetResult();
        await _release.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
    }
}

internal sealed class FakeTelegramSetupHints : ITelegramSetupHints
{ public string? SuggestedChatId => TelegramDatabaseFixture.ChatId.ToString(System.Globalization.CultureInfo.InvariantCulture); }
