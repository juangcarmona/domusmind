namespace DomusMind.Contracts.Responsibilities;

public sealed record CreateResponsibilityDomainRequest(string Name, Guid FamilyId, string? Color = null,
    Guid? PrimaryOwnerId = null, IReadOnlyCollection<Guid>? SecondaryOwnerIds = null);
