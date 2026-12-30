using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

/// <summary>Tells a member which models process what the household asks (BR-HOUSEHOLD-CONTENT-PROCESSING). The deployment configures them.</summary>
internal static class GetModelsInUse
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/models", async (Guid familyId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (user.UserId is not { } member) return Results.Unauthorized();
            return await queries.Dispatch(new Query(familyId, member), ct) is { } models ? Results.Ok(models) : Results.Forbid();
        }).Produces<IReadOnlyList<ModelInUse>>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
          .RequireAuthorization().WithTags("Models");

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<IReadOnlyList<ModelInUse>?>;

    internal sealed class Handler(IFamilyAuthorizationService families, IModelsInUse models) : IQueryHandler<Query, IReadOnlyList<ModelInUse>?>
    {
        public async Task<IReadOnlyList<ModelInUse>?> Handle(Query query, CancellationToken cancellationToken) =>
            await families.CanAccessFamilyAsync(query.UserId, query.FamilyId, cancellationToken) ? models.List() : null;
    }

    internal sealed class ModelsInUse(EndpointSelection selection, IOptions<ModelGatewayOptions> options) : IModelsInUse
    {
        public IReadOnlyList<ModelInUse> List()
        {
            var configured = options.Value;
            if (configured.ChatModel is { Length: > 0 } chat)
                return selection.Select(chat) is { } endpoint ? [InUse(endpoint, chat)] : [];

            return selection.Allowed().SelectMany(endpoint => endpoint.Models
                .Where(model => model != configured.EmbeddingModel).Select(model => InUse(endpoint, model))).ToArray();
        }

        private static ModelInUse InUse(ModelEndpointOptions endpoint, string model) => new(endpoint.Name, model, endpoint.Kind == EndpointKind.Local);
    }
}
