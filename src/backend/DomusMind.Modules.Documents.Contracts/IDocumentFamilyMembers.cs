namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentFamilyMember(Guid Id, Guid? AuthUserId, bool IsAdultManager);

public interface IDocumentFamilyMembers
{
    IReadOnlyList<DocumentFamilyMember> GetMembers(Guid familyId);
}
