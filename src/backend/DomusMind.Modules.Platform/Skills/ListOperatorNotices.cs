using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Lists the newest operator notices for the platform operator only. A notice names a version and its digest and holds no skill text.</summary>
internal static class ListOperatorNotices
{
    public const int Limit = 100;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/platform/operator-notices", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(), cancellationToken)).ToHttp(Results.Ok))
            .RequireAuthorization()
            .WithTags("Platform skills")
            .Produces<IReadOnlyList<OperatorNoticeResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query : IQuery<CallResult<IReadOnlyList<OperatorNoticeResponse>>>;

    internal sealed class Handler(ICurrentUser currentUser, IPlatformOperators operators, OperatorNotices notices)
        : IQueryHandler<Query, CallResult<IReadOnlyList<OperatorNoticeResponse>>>
    {
        public async Task<CallResult<IReadOnlyList<OperatorNoticeResponse>>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.UserId is not { } user) return CallResult<IReadOnlyList<OperatorNoticeResponse>>.Failed(CallStatus.Unauthorized);
            if (!operators.IsOperator(user)) return CallResult<IReadOnlyList<OperatorNoticeResponse>>.Failed(CallStatus.Forbidden);

            return CallResult<IReadOnlyList<OperatorNoticeResponse>>.Ok(await notices.ListAsync(Limit, cancellationToken));
        }
    }
}
