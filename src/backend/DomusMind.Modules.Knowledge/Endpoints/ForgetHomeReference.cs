using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.RememberedFacts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class ForgetHomeReference
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete(ListHomeReferences.Path + "/{id:guid}", async (Guid id, ICurrentUser user, IUserFamilyAccessReader households,
                ICommandDispatcher dispatcher, CancellationToken ct) =>
            {
                if (user.UserId is not { } account) return Results.Unauthorized();
                if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family) return Results.StatusCode(403);
                return await dispatcher.Dispatch(new Command(family, account, id), ct)
                    ? Results.NoContent()
                    : Results.NotFound();
            })
            .RequireAuthorization().WithTags("Knowledge").Produces(204).Produces(401).Produces(403).Produces(404);

    internal sealed record Command(Guid Family, Guid Account, Guid Id) : ICommand<bool>;

    internal sealed class Handler(HomeReferenceFacts facts) : ICommandHandler<Command, bool>
    {
        public Task<bool> Handle(Command command, CancellationToken ct) => facts.RemoveAsync(command.Family, command.Account, command.Id, ct);
    }
}
