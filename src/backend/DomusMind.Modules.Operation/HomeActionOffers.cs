using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The member's own side of an action (web Chats): list what was shown, confirm it once, or cancel it. The signed-in account is
/// the member; the household is read from the core. This is the only way to confirm in the web app, and it needs the member's
/// own session, which an agent work token is not.
/// </summary>
internal static class HomeActionOffers
{
    internal sealed record OfferModel(string Code, string Description, DateTimeOffset ExpiresAt);

    internal sealed record ConfirmModel(string Status, string? Description, string? ReportedValue, DateTimeOffset? ReportedAt);

    public static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/home/action-offers").RequireAuthorization().WithTags("Homes");
        group.MapGet("/", async ([FromServices] ICurrentUser user, [FromServices] IUserFamilyAccessReader households, [FromServices] IHomeActions actions, CancellationToken cancellationToken) =>
            await AsAsker(user, households, cancellationToken) is not { } asker
                ? Results.Ok(Array.Empty<OfferModel>())
                : Results.Ok((await actions.PendingAsync(asker, cancellationToken)).Select(x => new OfferModel(x.Code, x.Description, x.ExpiresAt))));
        group.MapPost("/{code}/confirm", async (string code, [FromServices] ICurrentUser user, [FromServices] IUserFamilyAccessReader households, [FromServices] IHomeActions actions, CancellationToken cancellationToken) =>
            await AsAsker(user, households, cancellationToken) is not { } asker
                ? Results.NotFound()
                : Result(await actions.ConfirmAsync(asker, code, cancellationToken)));
        group.MapPost("/{code}/cancel", async (string code, [FromServices] ICurrentUser user, [FromServices] IUserFamilyAccessReader households, [FromServices] IHomeActions actions, CancellationToken cancellationToken) =>
            await AsAsker(user, households, cancellationToken) is not { } asker
                ? Results.NotFound()
                : Result(await actions.CancelAsync(asker, code, cancellationToken)));
    }

    private static async Task<HomeAsker?> AsAsker(ICurrentUser user, IUserFamilyAccessReader households, CancellationToken cancellationToken) =>
        user.UserId is { } id && await households.GetFamilyIdForUserAsync(id, cancellationToken) is { } family
            ? new HomeAsker(family, id, HomeChannel.WebChats) : null;

    private static IResult Result(HomeConfirmAnswer answer) => answer.Status == HomeConfirmStatus.NoSuchOffer
        ? Results.NotFound()
        : Results.Ok(new ConfirmModel(answer.Status.ToString(), answer.Description, answer.Reported?.Value, answer.Reported?.ObservedAt));
}
