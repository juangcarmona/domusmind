using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>
/// Turns automatic activation of small skill improvements on or off (BR-SKILL-ACTIVATION). The configured operator owner
/// may turn it on after verifier results are reviewed. Configuration alone never enables it.
/// </summary>
internal static class SetAutoActivation
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/platform/skill-activation", async (
                AutoActivationBody body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(body.Enabled), cancellationToken)).ToHttp(enabled => Results.Ok(new AutoActivationBody(enabled))))
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<AutoActivationBody>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(bool Enabled) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ICurrentUser currentUser, IPlatformOperators operators, PlatformSettings settings) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<bool>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<bool>.Failed(CallStatus.Forbidden);

            if (command.Enabled && !settings.CanEnableAutoActivation(user))
                return CallResult<bool>.Failed(CallStatus.Conflict);

            await settings.SetAutoActivationAsync(command.Enabled, user, cancellationToken);
            return CallResult<bool>.Ok(command.Enabled);
        }
    }
}

/// <summary>The body of the switch, and its response.</summary>
internal sealed record AutoActivationBody(bool Enabled);
