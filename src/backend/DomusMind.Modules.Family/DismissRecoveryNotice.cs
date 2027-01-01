using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Family;

internal static class DismissRecoveryNotice
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete("/api/access/recovery-notices/{noticeId:guid}", async (Guid noticeId, IConfiguration configuration,
            ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (configuration["Authentication:Mode"] != "oidc-bff") return Results.NotFound();
            if (user.UserId is not { } id) return Results.Unauthorized();
            return await commands.Dispatch(new Command(id, noticeId), ct) ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization().WithTags("Families").Produces(204).Produces(404);
    }

    internal sealed record Command(Guid UserId, Guid NoticeId) : ICommand<bool>;

    internal sealed class Handler(IExternalIdentityAccess access) : ICommandHandler<Command, bool>
    {
        public Task<bool> Handle(Command command, CancellationToken cancellationToken) =>
            access.DismissNoticeAsync(command.UserId, command.NoticeId, cancellationToken);
    }
}
