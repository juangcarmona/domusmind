using DomusMind.Agents.Contracts;

namespace DomusMind.Agents.Host.Skills;

/// <summary>Where the host tells the operator about a skill version. The implementation calls the core; tests record.</summary>
internal interface ISkillNotices
{
    Task WriteAsync(string workToken, Guid itemId, OperatorNoticeRequest notice, CancellationToken cancellationToken);
}

/// <summary>Applies skill proposals and decisions that arrived as work. Returns the outcome word the item completes with.</summary>
internal sealed class SkillWork(SkillStore store, SkillVerifier verifier, ISkillNotices notices)
{
    public Task<string> HandleAsync(string kind, SkillWorkInput input, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        _ = (store, verifier, notices);
        throw new NotImplementedException();
    }
}
