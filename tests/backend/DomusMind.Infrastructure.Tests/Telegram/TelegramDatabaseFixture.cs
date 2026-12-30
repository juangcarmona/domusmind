using DomusMind.Modules.Calendar;
using DomusMind.Modules.Lists;
using Microsoft.Extensions.Configuration;
using DomusMind.Modules.Inbox;
using DomusMind.Modules.MealPlanning;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.DependencyInjection;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Tests;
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
    private readonly MigratedTestDatabase _database;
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
    public string ConnectionString => _connection;
    /// <summary>The simulated Home Assistant behind the Operation module when the fixture is created with homes.</summary>
    public SimulatedHomeAssistant? Home { get; private set; }
    public ServiceProvider Services { get; private set; } = null!;

    private TelegramDatabaseFixture(MigratedTestDatabase database, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? interceptor)
    {
        _database = database;
        _connection = database.ConnectionString;
        Options = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(_connection)
            .AddInterceptors(TelegramSharedInterceptors.Shared).Options;
        TelegramSharedInterceptors.Register(_connection, interceptor is null ? [Sql] : [Sql, interceptor]);
    }

    public static async Task<TelegramDatabaseFixture> CreateAsync(ITelegramUpdates? workerUpdates = null,
        Action<IServiceCollection>? configure = null, bool recoverAfterRestart = false, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? interceptor = null, bool withHomes = false)
    {
        var fixture = new TelegramDatabaseFixture(
            await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!), interceptor);
        await fixture.SeedAsync();
        var inboxServices = new ServiceCollection();
        inboxServices.AddInboxPersistence(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:domusmind"] = fixture._connection }).Build());
        await using (var inboxProvider = inboxServices.BuildServiceProvider())
            await InboxModule.MigrateInboxAsync(inboxProvider, CancellationToken.None);
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDocumentsModule(new ConfigurationBuilder().Build());
        // No hosted service runs here, so the removal gate is opened by hand (there is no ledger in this fixture).
        services.AddSingleton(new DomusMind.Modules.Documents.DocumentRemovalState(open: true));
        services.AddSingleton<DomusMind.Modules.Removals.Contracts.IRemovalLedger, DomusMind.Infrastructure.Tests.Documents.InMemoryRemovalLedger>();
        services.AddDocumentsPersistence(provider => provider.GetRequiredService<DomusMindDbContext>().Database.GetDbConnection());
        services.AddScoped<DomusMind.Modules.Documents.Contracts.IDocumentWriteLock, DomusMind.Infrastructure.Documents.DocumentWriteLock>();
        services.AddListsHandlers();
        services.AddDbContext<DomusMind.Modules.Lists.Persistence.ListsDbContext>(options =>
        {
            DomusMind.Modules.Lists.Persistence.ListsPersistence.Configure(options, fixture._connection);
            options.AddInterceptors(TelegramSharedInterceptors.Shared);
        });
        services.AddScoped<DomusMind.Application.Abstractions.Persistence.IEventLogCommitParticipant,
            DomusMind.Modules.Lists.Persistence.ListsEventCommitParticipant>();
        services.AddCalendarHandlers(new ConfigurationBuilder().Build());
        services.AddDbContext<DomusMind.Modules.Calendar.Persistence.CalendarDbContext>(options =>
        {
            DomusMind.Modules.Calendar.Persistence.CalendarPersistence.Configure(options, fixture._connection);
            options.AddInterceptors(TelegramSharedInterceptors.Shared);
        });
        services.AddScoped<DomusMind.Application.Abstractions.Persistence.IEventLogCommitParticipant,
            DomusMind.Modules.Calendar.Persistence.CalendarEventCommitParticipant>();
        var familyConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:domusmind"] = fixture._connection }).Build();
        DomusMind.Modules.Family.FamilyModule.AddFamilyModule(services);
        DomusMind.Modules.Family.FamilyModule.AddFamilyPersistence(services, familyConfig);
        services.AddScoped<DomusMind.Modules.HouseholdAssets.Contracts.IAssetReader, DomusMind.Modules.HouseholdAssets.Persistence.AssetReader>();
        services.AddMealPlanningPersistence(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:domusmind"] = fixture._connection }).Build());
        services.AddScoped<IMealPlanAgendaReader, MealPlanAgendaReader>();
        services.AddScoped(_ => new DomusMindDbContext(fixture.Options));
        services.AddDbContext<DomusMind.Modules.Tasks.Persistence.TasksDbContext>(options =>
            DomusMind.Modules.Tasks.Persistence.TasksPersistence.Configure(options, fixture._connection));
        services.AddScoped<DomusMind.Modules.Tasks.Contracts.ITaskReader, DomusMind.Modules.Tasks.Persistence.TaskReader>();
        services.AddDbContext<DomusMind.Modules.HouseholdAssets.Persistence.HouseholdAssetsDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<DomusMindDbContext>().Database.GetDbConnection()));
        services.AddScoped<IDomusMindDbContext>(p => p.GetRequiredService<DomusMindDbContext>());
        services.AddResponsibilitiesHandlers();
        services.AddResponsibilitiesPersistence(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:domusmind"] = fixture._connection }).Build());
        services.AddScoped<IFamilyAuthorizationService, FamilyAuthorizationService>();
        services.AddScoped<IAuthUserRepository, AuthUserRepository>();
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        services.AddScoped<TelegramAudienceContext>();
        services.AddScoped<TelegramDailyAgendaProducer>();
        services.AddScoped<ICommandHandler<AllowTelegramAssistant.Command, TelegramMutationResult>, AllowTelegramAssistant.Handler>();
        services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
        services.AddScoped<TelegramStreamStore>();
        services.AddScoped<ITelegramAgendaSettingsFence, TelegramLegacyAgendaFence>();
        services.AddScoped<TelegramReceiverRecovery>();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(new TelegramOptions
            { RecoverVerifiedAudienceAfterRestart = recoverAfterRestart }));
        services.AddScoped<TelegramUpdateProcessor>();
        services.AddScoped<TelegramExecutionFinalizer>();
        services.AddScoped<TelegramConversationTools>();
        services.AddScoped<ITelegramConversationTools>(sp => sp.GetRequiredService<TelegramConversationTools>());
        services.AddScoped<TelegramConversationAnswer>();
        services.AddScoped<TelegramAnswerExecution>();
        services.AddSingleton<IHouseholdProposalAdmission, OpenProposalAdmission>();
        services.AddScoped<TelegramPublicationScheduler>();
        services.AddScoped<TelegramReminders>();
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
        if (withHomes) await fixture.AddHomesAsync(services);
        fixture.Services = services.BuildServiceProvider();
        return fixture;
    }

    // The real Operation module on the same PostgreSQL database, with the simulated Home Assistant as its only adapter.
    private async Task AddHomesAsync(IServiceCollection services)
    {
        Home = new SimulatedHomeAssistant(Clock);
        services.AddSingleton(Home);
        services.AddSingleton<IHomeReadingAdapter>(Home);
        services.AddDbContext<OperationDbContext>(options => OperationPersistence.Configure(options, _connection));
        services.AddHomeConversations();
        await using var db = new OperationDbContext(OperationPersistence.Options(_connection));
        await db.Database.MigrateAsync();
    }

    private sealed class OpenProposalAdmission : IHouseholdProposalAdmission
    {
        public Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task<bool> LockDecisionAsync(Guid householdId, System.Data.Common.DbTransaction transaction, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    public OperationDbContext OpenOperation() => new(OperationPersistence.Options(_connection));

    private async Task SeedAsync()
    {
        await using var db = Open();
        var now = Clock.GetUtcNow().UtcDateTime;
        db.AuthUsers.AddRange(new AuthUser { UserId = ManagerId, Email = "manager@fixture.invalid",
                PasswordHash = "fixture-not-a-login", CreatedAtUtc = now, MemberId = ManagerPersonId },
            new AuthUser { UserId = MemberId, Email = "member@fixture.invalid",
                PasswordHash = "fixture-not-a-login", CreatedAtUtc = now });
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        var family = Family.Create(DomusMind.Domain.Family.FamilyId.From(FamilyId), FamilyName.Create("Telegram fixture"), "es", now);
        family.AddMember(DomusMind.Domain.Family.MemberId.From(ManagerPersonId), MemberName.Create("Manager"),
            MemberRole.Adult, true, null, now, ManagerId);
        family.AddMember(DomusMind.Domain.Family.MemberId.New(), MemberName.Create("Participant"),
            MemberRole.Adult, false, null, now, MemberId);
        db.Families.Add(family);
        db.UserFamilyAccesses.AddRange(new UserFamilyAccess { UserId = ManagerId, FamilyId = FamilyId, GrantedAtUtc = now },
            new UserFamilyAccess { UserId = MemberId, FamilyId = FamilyId, GrantedAtUtc = now });
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
    }

    public DomusMindDbContext Open() => new(Options);
    public DomusMind.Modules.Tasks.Persistence.TasksDbContext OpenTasks() => new(
        new DbContextOptionsBuilder<DomusMind.Modules.Tasks.Persistence.TasksDbContext>().UseNpgsql(_connection).Options);
    public DomusMind.Modules.HouseholdAssets.Persistence.HouseholdAssetsDbContext OpenAssets() => new(
        new DbContextOptionsBuilder<DomusMind.Modules.HouseholdAssets.Persistence.HouseholdAssetsDbContext>()
            .UseNpgsql(_connection).Options);
    public MealPlanningDbContext OpenMeals() => new(MealPlanningPersistence.Options(_connection));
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
        TelegramSharedInterceptors.Unregister(_connection);
        await _database.DisposeAsync();
    }
}

internal sealed class AdjustableTelegramClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-14T03:00:00Z");
    public override DateTimeOffset GetUtcNow() => Now;

    // The pacer awaits Task.Delay(due - Now, clock). The clock is frozen, so a real timer would wait up to
    // three real seconds per send for time that tests never let pass; fire it at once instead.
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        => base.CreateTimer(callback, state, dueTime == Timeout.InfiniteTimeSpan ? dueTime : TimeSpan.Zero, period);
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
