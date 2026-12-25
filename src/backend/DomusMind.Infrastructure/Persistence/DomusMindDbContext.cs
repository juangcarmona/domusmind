using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Persistence.Mcp;
using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

public sealed class DomusMindDbContext : DbContext, IDomusMindDbContext
{
    public DomusMindDbContext(DbContextOptions<DomusMindDbContext> options)
        : base(options)
    {
    }

    public DbSet<EventLogEntry> EventLog => Set<EventLogEntry>();

    public DbSet<AuthUser> AuthUsers => Set<AuthUser>();

    public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();

    public DbSet<Domain.Family.Family> Families => Set<Domain.Family.Family>();

    public DbSet<UserFamilyAccess> UserFamilyAccesses => Set<UserFamilyAccess>();

    public DbSet<McpWriteApprovalRecord> McpWriteApprovals => Set<McpWriteApprovalRecord>();

    public DbSet<McpIdempotencyRecord> McpIdempotency => Set<McpIdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseOpenIddict();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DomusMindDbContext).Assembly);
    }
}
