using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Application.Abstractions.Messaging;
namespace DomusMind.Modules.Setup;
internal static class GetSetupStatusEndpoint
{
    public static void Map(IEndpointRouteBuilder routes) => routes.MapGet("/api/setup/status",
        async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            Results.Ok(await dispatcher.Dispatch(new GetSetupStatusQuery(), cancellationToken)))
        .AllowAnonymous().WithTags("Setup").Produces<SetupStatusResponse>(200);
}





internal sealed record GetSetupStatusQuery : IQuery<SetupStatusResponse>;






internal sealed class GetSetupStatusQueryHandler : IQueryHandler<GetSetupStatusQuery, SetupStatusResponse>
{
    private readonly ISystemInitializationState _state;

    public GetSetupStatusQueryHandler(ISystemInitializationState state)
    {
        _state = state;
    }

    public async Task<SetupStatusResponse> Handle(GetSetupStatusQuery query, CancellationToken cancellationToken)
    {
        var initialized = await _state.IsInitializedAsync(cancellationToken);
        return new SetupStatusResponse(initialized);
    }
}
