using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class SetDocumentContentIndex
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/documents/{documentId:guid}/index",
                async (Guid familyId, Guid documentId, SetDocumentIndexRequest request, HttpContext http,
                    ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value,
                            documentId, request.Enabled), ct));
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("DocumentsContentIndex")
            .Produces<DocumentContentIndexModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId, bool Enabled,
        TelegramDocumentIndexConsent? TelegramConsent = null) : ICommand<DocumentContentIndexModel>;

    internal sealed class Handler(ManageDocumentContentIndex index) : ICommandHandler<Command, DocumentContentIndexModel>
    {
        public Task<DocumentContentIndexModel> Handle(Command command, CancellationToken ct) => index.SetAsync(command, ct);
    }
}
