using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents.Gmail;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class SearchAgentGmail
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/gmail/search", async (
            Guid id, HttpContext http, GmailSearchRequest input, IQueryDispatcher queries, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return (await queries.Dispatch(new Query(http.AgentPrincipal(), input), ct)).ToHttp(Results.Ok);
        }).RequireTool(GmailTools.Search)
        .Produces<GmailSearchResponse>().Produces(400).Produces(401).Produces(403).Produces(404).Produces(409);

    internal sealed record Query(AgentPrincipal Agent, GmailSearchRequest Input) : IQuery<CallResult<GmailSearchResponse>>;

    internal sealed class Handler(GmailAgentAccess access, GmailReadClient gmail)
        : IQueryHandler<Query, CallResult<GmailSearchResponse>>
    {
        public async Task<CallResult<GmailSearchResponse>> Handle(Query query, CancellationToken ct)
        {
            var (text, connection, pageToken) = query.Input;
            if (string.IsNullOrWhiteSpace(text) || text.Length > 512 || pageToken?.Length > 4096 ||
                (pageToken is not null && connection is null))
                return CallResult<GmailSearchResponse>.Failed(CallStatus.Invalid);
            if (await access.OwnerAsync(query.Agent, GmailTools.Search, ct) is not { } owner)
                return CallResult<GmailSearchResponse>.Failed(CallStatus.Forbidden);

            var mailboxes = await access.MailboxesAsync(owner, connection, ct);
            if (connection is not null && mailboxes.Length == 0)
                return CallResult<GmailSearchResponse>.Failed(CallStatus.NotFound);

            var results = new List<GmailMailboxSearch>(mailboxes.Length);
            foreach (var mailbox in mailboxes)
            {
                if (!await access.IsCurrentAsync(query.Agent, GmailTools.Search, ct))
                    return CallResult<GmailSearchResponse>.Failed(CallStatus.Forbidden);
                GmailSearchPage? page = null;
                if (await access.TokenAsync(owner, mailbox, ct) is { } token)
                {
                    try { page = await gmail.SearchAsync(token, text, pageToken, ct); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
                    catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException) { }
                }
                if (page is null || !await access.IsCurrentAsync(owner, mailbox, ct))
                    results.Add(new(mailbox.Id, mailbox.Address, "unavailable", null, []));
                else
                    results.Add(new(mailbox.Id, mailbox.Address, page.IsPartial ? "partial" : "available", page.NextPageToken,
                        (page.Threads ?? []).Select(thread => GmailAgentAccess.Project(thread, includeBody: false)).ToArray()));
            }

            if (!await access.IsCurrentAsync(query.Agent, GmailTools.Search, ct))
                return CallResult<GmailSearchResponse>.Failed(CallStatus.Forbidden);
            for (var index = 0; index < mailboxes.Length; index++)
                if (!await access.IsCurrentAsync(owner, mailboxes[index], ct))
                    results[index] = results[index] with { Coverage = "unavailable", NextPageToken = null, Threads = [] };

            return CallResult<GmailSearchResponse>.Ok(new GmailSearchResponse(results));
        }
    }
}
