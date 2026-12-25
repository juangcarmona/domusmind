namespace DomusMind.Modules.Documents.Contracts;

public interface IDocumentAssetAvailability
{
    Task<bool> IsActiveAsync(Guid familyId, Guid assetId, CancellationToken cancellationToken);
}
