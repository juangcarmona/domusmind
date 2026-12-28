using DomusMind.Modules.Languages.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Languages.Persistence;

internal sealed class SupportedLanguageReader : ISupportedLanguageReader
{
    private readonly LanguagesDbContext _db;

    public SupportedLanguageReader(LanguagesDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<SupportedLanguageItem>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.SupportedLanguages
            .AsNoTracking()
            .Where(l => l.IsActive)
            .OrderBy(l => l.SortOrder)
            .Select(l => new SupportedLanguageItem(
                l.Code,
                l.Culture,
                l.DisplayName,
                l.NativeDisplayName,
                l.IsDefault,
                l.SortOrder))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsActiveAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _db.SupportedLanguages
            .AsNoTracking()
            .AnyAsync(l => l.IsActive && l.Code == code, cancellationToken);
    }
}
