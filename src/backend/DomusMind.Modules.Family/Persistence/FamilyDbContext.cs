using DomusMind.Domain.Family;
using FamilyAggregate = DomusMind.Domain.Family.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Family.Persistence;

internal sealed class FamilyDbContext(DbContextOptions<FamilyDbContext> options) : DbContext(options)
{
    public const string Schema = "family";

    public DbSet<FamilyAggregate> Families => Set<FamilyAggregate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Departure>(builder =>
        {
            builder.ToTable("departures");
            builder.HasKey(d => d.MemberId);
            builder.Property(d => d.MemberId).HasColumnName("member_id");
            builder.Property(d => d.Token).HasColumnName("token");
            builder.Property(d => d.Step).HasColumnName("step");
            builder.Property(d => d.SessionVersion).HasColumnName("session_version");
        });
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FamilyDbContext).Assembly);
    }
}
