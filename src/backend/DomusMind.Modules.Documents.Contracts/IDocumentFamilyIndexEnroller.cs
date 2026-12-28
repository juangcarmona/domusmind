namespace DomusMind.Modules.Documents.Contracts;

public interface IDocumentFamilyIndexEnroller
{
    Task<string> EnrollAsync(Guid familyId, Guid documentId, Guid fileRevisionId,
        CancellationToken cancellationToken);
}
