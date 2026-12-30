namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Platform's current configured operator tuple; Operation independently checks node grants and source readiness.</summary>
public interface IRepositoryOperatorProfile
{
    RepositoryOperatorProfile? Current(Guid ownerAccountId);
}

public sealed record RepositoryOperatorProfile(Guid OwnerAccountId, Guid NodeId, Guid Revision, int ModelCallsLimit, int TokensLimit);
