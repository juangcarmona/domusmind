using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

internal sealed class OperationHomeOperatorOptions
{
    internal const string Section = "Platform:Operators";
    public List<Guid> UserIds { get; set; } = [];
}

internal static class OperationHomeOperatorPolicy
{
    internal const string Name = "OperateHomeConnections";

    internal static void Configure(AuthorizationOptions options, IOptions<OperationHomeOperatorOptions> operators)
    {
        foreach (var name in new[] { Name, OperationPolicies.Operator })
            options.AddPolicy(name, policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
            context.User.HasClaim("roles", OperationPolicies.OperatorRole) || context.User.IsInRole(OperationPolicies.OperatorRole)
            || Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                && userId != Guid.Empty && operators.Value.UserIds.Contains(userId)));
    }
}
