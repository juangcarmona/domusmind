using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

internal sealed class NodeOperatorOptions
{
    internal const string Section = "Operation:Operators";
    public List<Guid> UserIds { get; set; } = [];
}

internal static class NodeOperatorPolicy
{
    internal static void Configure(AuthorizationOptions options, IOptions<NodeOperatorOptions> operators) =>
        options.AddPolicy(OperationPolicies.Operator, policy => policy.RequireAuthenticatedUser().RequireAssertion(context =>
            context.User.HasClaim("roles", OperationPolicies.OperatorRole) || context.User.IsInRole(OperationPolicies.OperatorRole)
            || Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                && userId != Guid.Empty && operators.Value.UserIds.Contains(userId)));
}
