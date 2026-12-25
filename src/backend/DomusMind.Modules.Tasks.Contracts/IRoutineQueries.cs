using DomusMind.Contracts.Tasks;

namespace DomusMind.Modules.Tasks.Contracts;

/// <summary>Authorized routine listing for non-HTTP callers; throws <see cref="TasksException"/> on refusal.</summary>
public interface IRoutineQueries
{
    Task<RoutineListResponse> ListAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken);
}
