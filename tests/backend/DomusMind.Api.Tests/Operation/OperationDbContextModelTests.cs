using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Api.Tests.Operation;

/// <summary>ADR-0023: the Operation context maps only the schema "operation" and keeps its history table there.</summary>
public sealed class OperationDbContextModelTests
{
    private const string FakeConnection = "Host=localhost;Database=model_only;Username=model_only";

    [Fact]
    public void The_context_maps_only_the_operation_schema_and_keeps_its_history_table_there()
    {
        using var db = new OperationDbContext(OperationPersistence.Options(FakeConnection));

        var entityTypes = db.Model.GetEntityTypes().ToArray();

        entityTypes.Select(e => e.GetTableName()).Should().BeEquivalentTo(
            "nodes", "enrolment_tokens", "capabilities", "node_grants", "node_requests", "change_confirmations", "observations", "home_assistant_connections", "home_assistant_operations", "home_assistant_entities", "home_action_offers", "home_classification_proposals", "node_executions", "node_execution_progress", "repository_preparations", "repository_applications", "recipe_approvals", "recipe_runs");
        entityTypes.Select(e => e.GetSchema() ?? db.Model.GetDefaultSchema()).Should().OnlyContain(schema => schema == "operation");
        db.GetService<IHistoryRepository>().GetCreateScript().Should().Contain("operation.\"__EFMigrationsHistory\"");
    }

    [Fact]
    public void Enums_are_stored_as_text_and_the_security_relevant_columns_are_unique()
    {
        using var db = new OperationDbContext(OperationPersistence.Options(FakeConnection));
        var nodes = db.Model.FindEntityType(typeof(DomusMind.Modules.Operation.Domain.OperationNode))!;
        var requests = db.Model.FindEntityType(typeof(DomusMind.Modules.Operation.Domain.NodeWorkRequest))!;
        var tokens = db.Model.FindEntityType(typeof(DomusMind.Modules.Operation.Domain.EnrolmentToken))!;

        nodes.FindProperty("State")!.GetProviderClrType().Should().Be(typeof(string));
        nodes.GetIndexes().Where(i => i.IsUnique).Select(i => string.Join(",", i.Properties.Select(p => p.Name)))
            .Should().Contain(["Name", "CertificateFingerprint"]);
        requests.GetIndexes().Where(i => i.IsUnique).Select(i => string.Join(",", i.Properties.Select(p => p.Name)))
            .Should().Contain("IdempotencyKey");
        tokens.GetIndexes().Where(i => i.IsUnique).Select(i => string.Join(",", i.Properties.Select(p => p.Name)))
            .Should().Contain("TokenHash");
    }
}
