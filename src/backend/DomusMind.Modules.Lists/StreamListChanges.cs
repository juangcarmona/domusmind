using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Lists;

internal static class StreamListChanges
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/shared-lists/{listId:guid}/events", Stream)
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal static async Task Stream(Guid listId, HttpContext http, ICurrentUser user, IQueryDispatcher queries,
        IListChangeNotifier notifier, CancellationToken ct)
    {
        var response = http.Response;
        using var subscription = notifier.Subscribe(listId);

        try
        {
            await queries.Dispatch(new GetListDetail.Query(listId, user.UserId!.Value), ct);
        }
        catch (ListException ex)
        {
            response.StatusCode = ex.Code switch
            {
                ListErrorCode.ListNotFound => StatusCodes.Status404NotFound,
                ListErrorCode.AccessDenied => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status400BadRequest,
            };
            return;
        }

        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";
        response.Headers["X-Accel-Buffering"] = "no";
        await response.WriteAsync("event: refresh\ndata: {}\n\n", ct);
        await response.Body.FlushAsync(ct);

        var changesReady = subscription.Changes.WaitToReadAsync(ct).AsTask();
        while (true)
        {
            var heartbeat = Task.Delay(TimeSpan.FromSeconds(15), ct);
            var completed = await Task.WhenAny(changesReady, heartbeat);
            if (completed == heartbeat)
            {
                try
                {
                    await queries.Dispatch(new GetListDetail.Query(listId, user.UserId!.Value), ct);
                }
                catch (ListException)
                {
                    await response.WriteAsync("event: closed\ndata: {}\n\n", ct);
                    await response.Body.FlushAsync(ct);
                    return;
                }

                await response.WriteAsync(": keep-alive\n\n", ct);
                await response.Body.FlushAsync(ct);
                continue;
            }

            if (!await changesReady)
                break;

            while (subscription.Changes.TryRead(out _))
            {
                await response.WriteAsync("event: refresh\ndata: {}\n\n", ct);
                await response.Body.FlushAsync(ct);
            }

            changesReady = subscription.Changes.WaitToReadAsync(ct).AsTask();
        }
    }
}
