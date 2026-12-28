namespace DomusMind.Modules.Documents.Contracts;

public interface IDocumentFamilyTimeZoneReader
{
    Task<string?> GetTimeZoneIdAsync(Guid familyId, CancellationToken cancellationToken);
}
