using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Reads and writes the platform's named switches. The automatic-activation switch starts off and only the operator endpoint writes it.</summary>
internal sealed class PlatformSettings(PlatformDbContext db, TimeProvider clock)
{
    private const string AutoActivationKey = "skills.auto_activation";
    private const string On = "on";
    private const string Off = "off";

    public async Task<bool> AutoActivationAsync(CancellationToken cancellationToken) =>
        await db.Settings.AsNoTracking().Where(s => s.Key == AutoActivationKey).Select(s => s.Value).SingleOrDefaultAsync(cancellationToken) == On;

    public async Task SetAutoActivationAsync(bool enabled, Guid by, CancellationToken cancellationToken)
    {
        var row = await db.Settings.SingleOrDefaultAsync(s => s.Key == AutoActivationKey, cancellationToken);
        if (row is null) db.Settings.Add(row = new PlatformSetting { Key = AutoActivationKey });
        row.Value = enabled ? On : Off;
        row.UpdatedAt = clock.GetUtcNow();
        row.UpdatedBy = by;
        await db.SaveChangesAsync(cancellationToken);
    }
}
