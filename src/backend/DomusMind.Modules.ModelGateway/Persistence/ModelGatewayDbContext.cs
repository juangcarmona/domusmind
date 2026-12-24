using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.ModelGateway.Persistence;

/// <summary>
/// The Model gateway module DbContext (ADR-0023). It maps only the schema "models" and keeps its own migrations
/// history table inside that schema.
/// </summary>
internal sealed class ModelGatewayDbContext(DbContextOptions<ModelGatewayDbContext> options) : DbContext(options)
{
    public const string Schema = "models";

    public DbSet<ModelCall> ModelCalls => Set<ModelCall>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ModelGatewayDbContext).Assembly);
    }
}
