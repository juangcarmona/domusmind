using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Persistence;

/// <summary>The Operation module DbContext (ADR-0023). It maps only the schema "operation" and keeps its migrations history table there.</summary>
internal sealed class OperationDbContext(DbContextOptions<OperationDbContext> options) : DbContext(options)
{
    public const string Schema = "operation";

    public DbSet<HomeAssistantConnection> HomeAssistantConnections => Set<HomeAssistantConnection>();
    public DbSet<HomeAssistantEntity> HomeAssistantEntities => Set<HomeAssistantEntity>();
    public DbSet<HomeAssistantOperation> HomeAssistantOperations => Set<HomeAssistantOperation>();
    public DbSet<HomeActionRecord> HomeActionRecords => Set<HomeActionRecord>();
    public DbSet<HomeClassificationProposal> HomeClassificationProposals => Set<HomeClassificationProposal>();
    public DbSet<OperationNode> Nodes => Set<OperationNode>();
    public DbSet<EnrolmentToken> EnrolmentTokens => Set<EnrolmentToken>();
    public DbSet<Capability> Capabilities => Set<Capability>();
    public DbSet<NodeGrant> Grants => Set<NodeGrant>();
    public DbSet<NodeWorkRequest> Requests => Set<NodeWorkRequest>();
    public DbSet<RecipeApproval> RecipeApprovals => Set<RecipeApproval>();
    public DbSet<RecipeRun> RecipeRuns => Set<RecipeRun>();
    public DbSet<ChangeConfirmation> Confirmations => Set<ChangeConfirmation>();
    public DbSet<Observation> Observations => Set<Observation>();
    public DbSet<DomusMind.Domain.Operation.RepositoryPreparation> RepositoryPreparations => Set<DomusMind.Domain.Operation.RepositoryPreparation>();
    public DbSet<NodeExecution> Executions => Set<NodeExecution>();
    public DbSet<DomusMind.Domain.Operation.RepositoryApplication> RepositoryApplications => Set<DomusMind.Domain.Operation.RepositoryApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OperationDbContext).Assembly);
    }
}
