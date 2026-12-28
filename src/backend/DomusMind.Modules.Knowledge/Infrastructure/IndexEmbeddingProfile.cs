using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Knowledge.Infrastructure;

internal sealed class IndexEmbeddingProfile
{
    internal const int SingleRowId = 1;

    public int Id { get; set; } = SingleRowId;
    public string? Profile { get; set; }
}

internal sealed class IndexEmbeddingProfileConfiguration : IEntityTypeConfiguration<IndexEmbeddingProfile>
{
    public void Configure(EntityTypeBuilder<IndexEmbeddingProfile> builder)
    {
        builder.ToTable("index_embedding_profile", table =>
            table.HasCheckConstraint("ck_index_embedding_profile_single_row", "id = 1"));
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(row => row.Profile).HasColumnName("profile");
        builder.HasData(new IndexEmbeddingProfile());
    }
}

internal static class IndexProfileFence
{
    internal static async Task<bool> IsCompatibleAsync(KnowledgeDbContext db, string profile, CancellationToken ct)
    {
        var current = await db.IndexProfile.AsNoTracking().Select(row => row.Profile).SingleAsync(ct);
        return await CanUseAsync(db, current, profile, ct);
    }

    internal static Task<IndexEmbeddingProfile> LockAsync(KnowledgeDbContext db, bool exclusive, CancellationToken ct) =>
        (exclusive
            ? db.IndexProfile.FromSqlRaw("SELECT * FROM knowledge.index_embedding_profile WHERE id = 1 FOR UPDATE")
            : db.IndexProfile.FromSqlRaw("SELECT * FROM knowledge.index_embedding_profile WHERE id = 1 FOR SHARE"))
        .AsNoTracking().SingleAsync(ct);

    internal static async Task<bool> CanUseAsync(KnowledgeDbContext db, string? current, string expected, CancellationToken ct) =>
        current is null ? !await db.Passages.AnyAsync(ct) : current == expected;

    internal static Task<int> SetAsync(KnowledgeDbContext db, string profile, CancellationToken ct) =>
        db.IndexProfile.ExecuteUpdateAsync(update => update.SetProperty(row => row.Profile, profile), ct);
}
