using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Modules.Chats.Persistence;
using DomusMind.Modules.Responsibilities.Persistence;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace DomusMind.Tests.HouseholdAssets;

public sealed class AssetPostgreSqlFixture : IAsyncLifetime
{
    private string? adminConnection;
    private string? schema;
    private MigratedTestDatabase? database;
    public DbContextOptions<DomusMindDbContext> Options { get; private set; } = null!;
    public Guid UserId { get; } = Guid.NewGuid();
    public FamilyId FamilyId { get; } = FamilyId.New();
    public FamilyId ForeignFamilyId { get; } = FamilyId.New();
    public MemberId MemberId { get; } = MemberId.New();
    public MemberId ForeignMemberId { get; } = MemberId.New();
    public ResponsibilityDomainId AreaId { get; } = ResponsibilityDomainId.New();
    public ResponsibilityDomainId ForeignAreaId { get; } = ResponsibilityDomainId.New();

    public DomusMindDbContext CreateContext() => new(Options);

    public HouseholdAssetsDbContext CreateModuleContext(DomusMindDbContext core) => new(
        new DbContextOptionsBuilder<HouseholdAssetsDbContext>()
            .UseNpgsql(core.Database.GetDbConnection(), npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", HouseholdAssetsDbContext.Schema)).Options);

    internal ResponsibilitiesDbContext CreateResponsibilitiesContext() => new(ResponsibilitiesPersistence.Options(ConnectionString));

    internal ChatsDbContext CreateChatsContext() => new(ChatsPersistence.Options(ConnectionString));

    internal FamilyDbContext CreateFamilyContext() => new(FamilyPersistence.Options(ConnectionString));

    internal TasksDbContext CreateTasksContext() => new(new DbContextOptionsBuilder<TasksDbContext>()
        .UseNpgsql(ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", TasksDbContext.Schema)).Options);

    public string ConnectionString { get; private set; } = string.Empty;

    public Task InitializeAsync() => InitializeAtMigrationAsync();

    public async Task InitializeAtMigrationAsync(string? targetMigration = null)
    {
        adminConnection = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(adminConnection)) return;
        // Only the latest model can come from the shared template; partial migrations need their own schema.
        string connection;
        if (targetMigration is null)
        {
            database = await MigratedTestDatabase.CreateAsync(adminConnection);
            connection = database.ConnectionString;
        }
        else
        {
            schema = $"asset_foundation_{Guid.NewGuid():N}";
            await using var admin = new NpgsqlConnection(adminConnection);
            await admin.OpenAsync();
            await using var create = admin.CreateCommand();
            create.CommandText = $"CREATE SCHEMA \"{schema}\"";
            await create.ExecuteNonQueryAsync();
            connection = new NpgsqlConnectionStringBuilder(adminConnection) { SearchPath = schema, MaxPoolSize = 5 }.ConnectionString;
        }
        ConnectionString = connection;
        Options = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connection).Options;
        await using var db = CreateContext();
        if (targetMigration is not null) await db.GetService<IMigrator>().MigrateAsync(targetMigration);
        if (targetMigration is null)
        {
            await using var households = CreateFamilyContext();
            var family = Domain.Family.Family.Create(FamilyId, FamilyName.Create("Assets household"), "en", DateTime.UtcNow);
            family.AddMember(MemberId, MemberName.Create("Responsible member"), MemberRole.Adult, DateTime.UtcNow);
            family.LinkMemberAccount(MemberId, UserId, DateTime.UtcNow);
            var other = Domain.Family.Family.Create(ForeignFamilyId, FamilyName.Create("Other household"), "en", DateTime.UtcNow);
            other.AddMember(ForeignMemberId, MemberName.Create("Other member"), MemberRole.Adult, DateTime.UtcNow);
            households.Families.AddRange(family, other);
            await households.SaveChangesAsync();
        }
        else
        {
            // Before the Family module existed the household tables lived in the core schema.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO families (id, name, primary_language_code, created_at_utc)
                VALUES ({FamilyId.Value}, 'Assets household', 'en', now()), ({ForeignFamilyId.Value}, 'Other household', 'en', now())
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO family_members (id, family_id, name, role, joined_at_utc, is_manager)
                VALUES ({MemberId.Value}, {FamilyId.Value}, 'Responsible member', 'Adult', now(), false),
                       ({ForeignMemberId.Value}, {ForeignFamilyId.Value}, 'Other member', 'Adult', now(), false)
                """);
        }
        db.AuthUsers.Add(new AuthUser { UserId = UserId, Email = $"{UserId:N}@test.invalid", PasswordHash = "Test-only", CreatedAtUtc = DateTime.UtcNow });
        db.UserFamilyAccesses.Add(new UserFamilyAccess { UserId = UserId, FamilyId = FamilyId.Value, GrantedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        if (targetMigration is not null) return;
        await using var areas = CreateResponsibilitiesContext();
        areas.Areas.AddRange(
            ResponsibilityDomain.Create(AreaId, FamilyId, ResponsibilityAreaName.Create("Maintenance"), HexColor.From("#6A4C93"), DateTime.UtcNow),
            ResponsibilityDomain.Create(ForeignAreaId, ForeignFamilyId, ResponsibilityAreaName.Create("Other area"), HexColor.From("#6A4C93"), DateTime.UtcNow));
        await areas.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(adminConnection)) return;
        if (database is not null) await database.DisposeAsync();
        if (schema is null) return;
        using var pool = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(pool);
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var drop = admin.CreateCommand();
        drop.CommandText = $"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE";
        await drop.ExecuteNonQueryAsync();
    }
}

public sealed class AssetPostgreSqlFactAttribute : FactAttribute
{
    public AssetPostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Set DOMUSMIND_TEST_POSTGRES to run the PostgreSQL asset tests.";
    }
}
