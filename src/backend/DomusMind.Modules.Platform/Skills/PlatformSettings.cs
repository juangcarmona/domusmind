using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Reads and writes the platform's named switches. The automatic-activation switch starts off and only the operator endpoint writes it.</summary>
internal sealed class PlatformSettings(
    PlatformDbContext db, TimeProvider clock, IPlatformOperators operators, IOptions<SkillAutoActivationOptions> configuration)
{
    private const string AutoActivationKey = "skills.auto_activation";
    private const string OnPrefix = "on:";
    private const string Off = "off";

    public bool CanEnableAutoActivation(Guid user) =>
        Guid.TryParse(configuration.Value.OwnerUserId, out var owner) && owner != Guid.Empty && user == owner &&
        operators.IsOperator(owner) && SkillReview.IsValidDigest(configuration.Value.ReviewedEvidenceDigest);

    public async Task<bool> AutoActivationAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(configuration.Value.OwnerUserId, out var owner) || !CanEnableAutoActivation(owner))
            return false;

        var value = OnPrefix + configuration.Value.ReviewedEvidenceDigest;
        return await db.Settings.AsNoTracking().AnyAsync(row =>
            row.Key == AutoActivationKey && row.Value == value && row.UpdatedBy == owner, cancellationToken);
    }

    public async Task SetAutoActivationAsync(bool enabled, Guid by, CancellationToken cancellationToken)
    {
        var row = await db.Settings.SingleOrDefaultAsync(s => s.Key == AutoActivationKey, cancellationToken);
        if (row is null) db.Settings.Add(row = new PlatformSetting { Key = AutoActivationKey });
        row.Value = enabled ? OnPrefix + configuration.Value.ReviewedEvidenceDigest : Off;
        row.UpdatedAt = clock.GetUtcNow();
        row.UpdatedBy = by;
        await db.SaveChangesAsync(cancellationToken);
    }
}


/// <summary>Trusted installation configuration identifying the owner and the verifier evidence they reviewed.</summary>
internal sealed class SkillAutoActivationOptions
{
    internal const string Section = "Platform:Skills:AutoActivation";

    public string? OwnerUserId { get; set; }
    public string? ReviewedEvidenceDigest { get; set; }
}
