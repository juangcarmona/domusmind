using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Auth;

/// <summary>A household manager is a linked member marked as manager (the domain allows only adults to be managers). Nobody else is, including an unlinked user.</summary>
public sealed class HouseholdManagerReaderTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [ExternalIdentityPostgresFact]
    public async Task Only_a_linked_adult_manager_is_a_household_manager()
    {
        await using var database = await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!);
        await using var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
        var manager = Guid.NewGuid();
        var adult = Guid.NewGuid();
        var family = Family.Create(FamilyId.New(), FamilyName.Create("Maple household"), "en", DateTime.UtcNow);
        family.AddMember(MemberId.New(), MemberName.Create("First Adult"), MemberRole.Adult, true, null, DateTime.UtcNow, manager);
        family.AddMember(MemberId.New(), MemberName.Create("Second Adult"), MemberRole.Adult, false, null, DateTime.UtcNow, adult);
        db.Families.Add(family);
        await db.SaveFamiliesAsync(Ct);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync(Ct);
        var reader = new DomusMind.Modules.Family.HouseholdManagerReader(db.FamilyContext);

        Assert.True(await reader.IsManagerAsync(manager, Ct));
        Assert.False(await reader.IsManagerAsync(adult, Ct));
        Assert.False(await reader.IsManagerAsync(Guid.NewGuid(), Ct));
    }
}
