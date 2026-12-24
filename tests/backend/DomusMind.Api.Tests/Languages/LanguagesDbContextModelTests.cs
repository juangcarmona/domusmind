using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Languages.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Api.Tests.Languages;

/// <summary>ADR-0023: a module DbContext maps only its own schema; the core context no longer maps the moved table.</summary>
public sealed class LanguagesDbContextModelTests
{
    private const string FakeConnection = "Host=localhost;Database=model_only;Username=model_only";

    [Fact]
    public void The_module_context_maps_only_the_languages_schema_and_keeps_its_history_table_there()
    {
        using var db = new LanguagesDbContext(LanguagesPersistence.Options(FakeConnection));

        var entityTypes = db.Model.GetEntityTypes().ToArray();

        entityTypes.Should().NotBeEmpty();
        entityTypes.Select(e => e.GetSchema() ?? db.Model.GetDefaultSchema())
            .Should().OnlyContain(schema => schema == "languages");
        db.GetService<IHistoryRepository>().GetCreateScript().Should().Contain("languages.\"__EFMigrationsHistory\"");
    }

    [Fact]
    public void The_core_context_no_longer_maps_supported_languages()
    {
        using var db = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(FakeConnection).Options);

        db.Model.GetEntityTypes().Select(e => e.GetTableName())
            .Should().NotContain("supported_languages");
    }
}
