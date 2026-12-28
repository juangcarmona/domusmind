using DomusMind.Modules.Documents.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Api.Tests.Documents;

public sealed class DocumentsDbContextModelTests
{
    [Fact]
    public void The_module_context_maps_only_six_document_tables_in_its_schema()
    {
        const string connection = "Host=localhost;Database=model_only;Username=model_only";
        var options = new DbContextOptionsBuilder<DocumentsDbContext>().UseNpgsql(connection,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", DocumentsDbContext.Schema)).Options;
        using var db = new DocumentsDbContext(options);

        db.Model.GetEntityTypes().Select(entity => entity.GetSchema() ?? db.Model.GetDefaultSchema())
            .Should().OnlyContain(schema => schema == "documents");
        db.Model.GetEntityTypes().Select(entity => entity.GetTableName()).Distinct().Should().BeEquivalentTo(
            "household_documents", "household_document_grants", "household_document_revisions",
            "household_document_content_index", "household_document_index_work", "household_document_synopses");
        db.GetService<IHistoryRepository>().GetCreateScript().Should()
            .Contain("documents.\"__EFMigrationsHistory\"");
        db.Database.HasPendingModelChanges().Should().BeFalse();
    }
}
