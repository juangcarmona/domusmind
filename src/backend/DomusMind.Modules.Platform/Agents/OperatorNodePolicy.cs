using System.Security.Claims;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Authorization;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class OperatorNodeRequirement : IAuthorizationRequirement;

internal sealed class OperatorNodePolicy(IPlatformOperators operators) : AuthorizationHandler<OperatorNodeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, OperatorNodeRequirement requirement)
    {
        var account = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (context.User.Identity?.IsAuthenticated == true && Guid.TryParse(account, out var owner) && operators.IsOperator(owner))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
