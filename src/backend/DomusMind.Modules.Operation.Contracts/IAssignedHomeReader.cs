namespace DomusMind.Modules.Operation.Contracts;

public interface IAssignedHomeReader
{
    Task<bool> IsAssignedAsync(Guid familyId, Guid homeId, CancellationToken cancellationToken);
}
