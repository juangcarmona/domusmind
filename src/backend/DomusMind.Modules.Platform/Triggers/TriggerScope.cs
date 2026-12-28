using System.Security.Claims;
using DomusMind.Modules.Platform.Skills;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Authorization policy of the trigger routes: an authenticated operator, by role claim or explicit platform configuration.</summary>
internal static class PlatformPolicies
{
    public const string Operator = "PlatformOperator";
    public const string OperatorRole = "operator";

    public static void Configure(AuthorizationOptions options, IPlatformOperators operators) =>
        options.AddPolicy(Operator, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.HasClaim("roles", OperatorRole) || context.User.IsInRole(OperatorRole)
                || Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && operators.IsOperator(userId)));
}

/// <summary>Who is asking and for which household. A trigger belongs to the household of the operator who manages it; no input names another.</summary>
internal sealed record TriggerCaller(Guid UserId, Guid HouseholdId);

internal interface ITriggerCallers
{
    Task<TriggerCaller?> ResolveAsync(CancellationToken cancellationToken);
}

internal sealed class TriggerCallers(ICurrentUser currentUser, IUserFamilyAccessReader households) : ITriggerCallers
{
    public async Task<TriggerCaller?> ResolveAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } user) return null;
        return await households.GetFamilyIdForUserAsync(user, cancellationToken) is { } household ? new TriggerCaller(user, household) : null;
    }
}
