using DomusMind.Modules.Inbox.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Inbox;

public sealed class InboxDbContextModelTests
{
    [Fact]
    public void Module_context_maps_only_its_schema()
    {
        using var db = new InboxDbContext(InboxPersistence.Options("Host=localhost;Database=model_only"));

        db.Model.GetEntityTypes()
            .Select(type => type.GetSchema())
            .Should().NotBeEmpty().And.OnlyContain(schema => schema == InboxDbContext.Schema);
    }
}
