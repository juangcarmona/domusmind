using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Languages.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Languages;

/// <summary>Returns all active supported languages. Public endpoint, no authentication required.</summary>
internal static class GetSupportedLanguages
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/languages", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                Results.Ok(await dispatcher.Dispatch(new Query(), cancellationToken)))
            .AllowAnonymous()
            .WithTags("Languages")
            .Produces<SupportedLanguagesResponse>(StatusCodes.Status200OK);

    internal sealed record Query : IQuery<SupportedLanguagesResponse>;

    internal sealed class Handler(ISupportedLanguageReader reader)
        : IQueryHandler<Query, SupportedLanguagesResponse>
    {
        public async Task<SupportedLanguagesResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            var items = await reader.GetActiveAsync(cancellationToken);
            return new SupportedLanguagesResponse(items);
        }
    }
}
