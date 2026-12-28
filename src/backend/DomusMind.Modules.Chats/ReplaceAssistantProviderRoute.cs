using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class ReplaceAssistantProviderRoute
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut(ChatAccess.Route + "/assistant/providers", async (Guid familyId,
            ReplaceAssistantProviderRouteRequest request, ICurrentUser currentUser, ICommandDispatcher commands,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
                Results.Ok(await commands.Dispatch(new Command(familyId, request.Targets, currentUser.UserId.Value), ct)));
        }).Produces<AssistantProviderRouteResponse>().Produces(StatusCodes.Status400BadRequest)
          .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound)
          .RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Command(Guid FamilyId, IReadOnlyList<AssistantProviderTargetRequest> Targets, Guid UserId)
        : ICommand<AssistantProviderRouteResponse>;

    internal sealed class Handler(IHouseholdReader household, IFamilyAuthorizationService authorization,
        IAssistantProviderRouteStore routes) : ICommandHandler<Command, AssistantProviderRouteResponse>
    {
        public async Task<AssistantProviderRouteResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            await ChatAccess.RequireFamilyAccessAsync(authorization, command.UserId, command.FamilyId, cancellationToken);
            var roster = await ChatAccess.RequireHouseholdAsync(household, command.FamilyId, cancellationToken);
            var member = roster.SingleOrDefault(x => x.AuthUserId == command.UserId);
            if (member?.IsManager != true)
                throw new UnauthorizedAccessException("Only a household manager can configure assistant providers.");

            Validate(command.Targets);
            var current = await routes.GetAsync(command.FamilyId, cancellationToken);
            var existing = current.Targets.ToDictionary(x => x.Id);
            var targets = command.Targets.Select(x => new AssistantProviderTarget(
                x.Id == Guid.Empty ? Guid.NewGuid() : x.Id,
                x.Name.Trim(),
                x.Hosting,
                x.Protocol,
                x.Endpoint.Trim(),
                x.Model.Trim(),
                string.IsNullOrWhiteSpace(x.ApiKey) && existing.TryGetValue(x.Id, out var saved)
                    ? saved.ApiKey
                    : string.IsNullOrWhiteSpace(x.ApiKey) ? null : x.ApiKey.Trim())).ToArray();

            var route = await routes.ReplaceAsync(command.FamilyId, targets, cancellationToken);
            return AssistantProviderRouteMapping.Map(route, canManage: true);
        }

        private static void Validate(IReadOnlyList<AssistantProviderTargetRequest> targets)
        {
            if (targets.Count is < 1 or > 3)
                throw new ArgumentException("A provider route must contain between one and three targets.");
            if (targets.Select(x => x.Id).Where(x => x != Guid.Empty).Distinct().Count()
                != targets.Count(x => x.Id != Guid.Empty))
                throw new ArgumentException("Provider target identifiers must be unique.");

            foreach (var target in targets)
            {
                if (string.IsNullOrWhiteSpace(target.Name) || target.Name.Trim().Length > 60)
                    throw new ArgumentException("Each provider target needs a name of at most 60 characters.");
                if (target.Hosting is not ("Hosted" or "Local"))
                    throw new ArgumentException("Provider hosting must be Hosted or Local.");
                if (target.Protocol is not ("Ollama" or "OpenAICompatible"))
                    throw new ArgumentException("Provider protocol must be Ollama or OpenAICompatible.");
                if (string.IsNullOrWhiteSpace(target.Model) || target.Model.Trim().Length > 120)
                    throw new ArgumentException("Each provider target needs a model identifier of at most 120 characters.");
                if (string.IsNullOrWhiteSpace(target.Endpoint) || target.Endpoint.Trim().Length > 1000
                    || !Uri.TryCreate(target.Endpoint.Trim(), UriKind.Absolute, out var endpoint)
                    || endpoint.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(endpoint.UserInfo))
                    throw new ArgumentException("Each provider target needs an absolute HTTP or HTTPS endpoint without embedded credentials.");
                if (target.Hosting == "Hosted" && endpoint.Scheme != Uri.UriSchemeHttps)
                    throw new ArgumentException("Hosted provider endpoints must use HTTPS.");
                if (target.ApiKey?.Length > 4000)
                    throw new ArgumentException("Provider credentials cannot exceed 4000 characters.");
            }
        }
    }
}
