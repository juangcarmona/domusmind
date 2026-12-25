using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class GetDocumentsPilotStatus
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/status",
                async (Guid familyId, HttpContext http, ICurrentUser user, IQueryDispatcher queries,
                    CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value), ct)); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentStatusModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<DocumentStatusModel>;

    internal sealed class Handler(DocumentAccess access, IDocumentStorage storage, IYakerClient? yaker = null,
        IHerdDocumentAnswersClient? documentAnswers = null) : IQueryHandler<Query, DocumentStatusModel>
    {
        public async Task<DocumentStatusModel> Handle(Query query, CancellationToken ct)
        {
            await access.RequireMemberAsync(query.FamilyId, query.UserId, ct, requirePilot: false);
            return new DocumentStatusModel(storage.IsEnabled, storage.IsAvailable, yaker is not null,
                storage.IsEnabled && yaker is not null && documentAnswers?.PersonalQuestionsEnabled == true);
        }
    }
}
