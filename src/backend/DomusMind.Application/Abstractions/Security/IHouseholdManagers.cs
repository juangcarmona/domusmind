namespace DomusMind.Application.Abstractions.Security;

/// <summary>Answers whether a signed-in user is a household manager, for modules that may not read the family model.</summary>
public interface IHouseholdManagers
{
    /// <summary>True when <paramref name="userId"/> is linked to an adult member of a family who is a manager there.</summary>
    Task<bool> IsManagerAsync(Guid userId, CancellationToken cancellationToken = default);
}
