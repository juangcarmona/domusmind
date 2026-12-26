using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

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
        IHerdDocumentAnswersClient? documentAnswers = null, IOptions<DocumentPilotOptions>? options = null,
        FamilyFilesLocation? location = null, IHouseholdFileMembers? households = null,
        NativeDocumentRetrieval? native = null, IDocumentAnswerComposer? composer = null)
        : IQueryHandler<Query, DocumentStatusModel>
    {
        public async Task<DocumentStatusModel> Handle(Query query, CancellationToken ct)
        {
            var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct, requirePilot: false);
            var files = location ?? (options is not null ? new FamilyFilesLocation(options) : null);
            var path = await access.IsManagerAsync(query.FamilyId, member, ct) ? files?.Describe() : null;
            var editable = path is not null && households is not null
                && await households.IsOnlyHouseholdAsync(query.FamilyId, ct);
            var searchConfigured = native is not null || yaker is not null;
            return new DocumentStatusModel(storage.IsEnabled, storage.IsAvailable, searchConfigured,
                storage.IsEnabled && searchConfigured && (composer?.PersonalQuestionsEnabled ?? documentAnswers?.PersonalQuestionsEnabled == true),
                path is { } selected ? Path.Combine(selected.Mount, selected.Folder) : null,
                editable ? path?.Mount : null, editable ? path?.Folder : null);
        }
    }
}
