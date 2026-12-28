namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Checks that a manager’s originating Chats request finished and still admits review.</summary>
public interface IHomeClassificationWork
{
    Task<bool> IsReviewableAsync(Guid requestId, Guid familyId, Guid userId, CancellationToken cancellationToken);
}
