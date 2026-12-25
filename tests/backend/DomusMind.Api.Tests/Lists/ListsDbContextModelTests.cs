using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Lists;

public sealed class ListsDbContextModelTests
{
    [Fact]
    public void Module_context_maps_only_its_schema()
    {
        using var db = new ListsDbContext(ListsPersistence.Options("Host=localhost;Database=model_only"));

        db.Model.GetEntityTypes()
            .Select(type => type.GetSchema())
            .Should().NotBeEmpty().And.OnlyContain(schema => schema == ListsDbContext.Schema);
    }
}
