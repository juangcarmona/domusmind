using DomusMind.Domain.Responsibilities;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Xunit;

namespace DomusMind.Infrastructure.Tests.HouseholdAssets;

public sealed class ResponsibilityAreaReaderTests(AssetPostgreSqlFixture fixture) : IClassFixture<AssetPostgreSqlFixture>
{
    [AssetPostgreSqlFact]
    public async Task Reader_scopes_area_data_to_the_household()
    {
        await using var db = fixture.CreateContext();
        var area = await db.Set<ResponsibilityDomain>().FindAsync(fixture.AreaId);
        Assert.NotNull(area);
        area.AssignPrimaryOwner(fixture.MemberId);
        await db.SaveChangesAsync();

        var reader = new ResponsibilityAreaReader(db);
        Assert.True(await reader.ExistsAsync(fixture.FamilyId.Value, fixture.AreaId.Value, default));
        Assert.False(await reader.ExistsAsync(fixture.FamilyId.Value, fixture.ForeignAreaId.Value, default));
        var names = await reader.GetNamesAsync(fixture.FamilyId.Value, default);
        Assert.Equal("Maintenance", names[fixture.AreaId.Value]);
        Assert.DoesNotContain(fixture.ForeignAreaId.Value, names.Keys);
        var assignments = await reader.GetAssignmentsAsync(fixture.FamilyId.Value, fixture.MemberId.Value, default);
        var assignment = Assert.Single(assignments);
        Assert.Equal("PrimaryOwner", assignment.Role);
        var active = await reader.GetActiveAsync(fixture.FamilyId.Value, null, 2, default);
        Assert.Equal(fixture.AreaId.Value, Assert.Single(active).Id);
        Assert.Empty(await reader.GetActiveAsync(fixture.FamilyId.Value,
            [fixture.ForeignAreaId.Value], 2, default));
        var existing = await reader.GetExistingIdsAsync(fixture.FamilyId.Value,
            [fixture.AreaId.Value, fixture.ForeignAreaId.Value], default);
        Assert.Equal(fixture.AreaId.Value, Assert.Single(existing));
    }
}
