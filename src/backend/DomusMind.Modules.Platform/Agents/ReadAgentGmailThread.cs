using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents.Gmail;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class ReadAgentGmailThread
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/gmail/thread", async (
            Guid id, HttpContext http, GmailReadRequest input, IQueryDispatcher queries, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return (await queries.Dispatch(new Query(http.AgentPrincipal(), input), ct)).ToHttp(Results.Ok);
        }).RequireTool(GmailTools.Read)
        .Produces<GmailThreadEvidence>().Produces(400).Produces(401).Produces(403).Produces(404).Produces(409).Produces(503);

    internal sealed record Query(AgentPrincipal Agent, GmailReadRequest Input) : IQuery<CallResult<GmailThreadEvidence>>;

    internal sealed class Handler(GmailAgentAccess access, GmailReadClient gmail)
        : IQueryHandler<Query, CallResult<GmailThreadEvidence>>
    {
        public async Task<CallResult<GmailThreadEvidence>> Handle(Query query, CancellationToken ct)
        {
            if (query.Input.ConnectionId == Guid.Empty || string.IsNullOrWhiteSpace(query.Input.ThreadId) ||
                query.Input.ThreadId.Length > 128)
                return CallResult<GmailThreadEvidence>.Failed(CallStatus.Invalid);
            if (await access.OwnerAsync(query.Agent, GmailTools.Read, ct) is not { } owner)
                return CallResult<GmailThreadEvidence>.Failed(CallStatus.Forbidden);
            if ((await access.MailboxesAsync(owner, query.Input.ConnectionId, ct)).SingleOrDefault() is not { } mailbox)
                return CallResult<GmailThreadEvidence>.Failed(CallStatus.NotFound);
            if (await access.TokenAsync(owner, mailbox, ct) is not { } token)
                return CallResult<GmailThreadEvidence>.Failed(CallStatus.Unavailable);

            GmailThread thread;
            try { thread = await gmail.ReadThreadAsync(token, query.Input.ThreadId, ct); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            { return CallResult<GmailThreadEvidence>.Failed(CallStatus.Unavailable); }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException)
            { return CallResult<GmailThreadEvidence>.Failed(CallStatus.Unavailable); }

            if (!await access.IsCurrentAsync(query.Agent, GmailTools.Read, ct) ||
                !await access.IsCurrentAsync(owner, mailbox, ct))
                return CallResult<GmailThreadEvidence>.Failed(CallStatus.Forbidden);
            return CallResult<GmailThreadEvidence>.Ok(GmailAgentAccess.Project(thread, includeBody: true));
        }
    }
}
