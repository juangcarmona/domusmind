namespace DomusMind.Contracts.HouseholdAssets;

public sealed record AssetDetailsRequest(
    string Name, string Category, string? Make = null, string? Model = null, string? SerialNumber = null,
    string? ManagementBasis = null, Guid? ParentAssetId = null, Guid? LocationId = null,
    Guid? ResponsibleMemberId = null, Guid? ResponsibleAreaId = null, AssetStorageDetails? Storage = null)
{
    /// <summary>When provided on an update, the currently observed asset revision.</summary>
    public long? ExpectedRevision { get; init; }
}

public sealed record AssetResponse(
    Guid Id, Guid FamilyId, string Name, string Category, string? Make, string? Model, string? SerialNumber,
    string? ManagementBasis, Guid? ParentAssetId, Guid? LocationId, Guid? ResponsibleMemberId,
    Guid? ResponsibleAreaId, string Status)
{
    public long Revision { get; init; }
    public AssetStorageDetails? Storage { get; init; }
}

public sealed record AssetStorageDetails(string? Placement, int? Quantity, int? Vintage);

public sealed record CreateAssetLocationRequest(string Name, string? Address = null, Guid? HomeId = null);
public sealed record AssetLocationResponse(Guid Id, Guid FamilyId, string Name, string? Address, Guid? HomeId = null);
