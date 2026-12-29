using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning;

/// <summary>Makes a Draft the working plan of its week (UC-MEALS-PROMOTE-PLAN).</summary>
internal static class ActivateMealPlan
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/meal-plans/{planId:guid}/activate", (Guid planId,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
            MealPlanningEndpoint.Execute(currentUser, async userId =>
                Results.Ok(await commands.Dispatch(new Command(planId, userId), ct))))
            .Produces<MealPlanStatusResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization().WithTags("MealPlans");
    }

    internal sealed record Command(Guid MealPlanId, Guid RequestedByUserId) : ICommand<MealPlanStatusResponse>;

    internal sealed class Handler(MealPlanningDbContext db, IEventLogWriter events, IFamilyAuthorizationService authorization)
        : ICommandHandler<Command, MealPlanStatusResponse>
    {
        public async Task<MealPlanStatusResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            var id = MealPlanId.From(command.MealPlanId);
            var plan = await db.Set<MealPlan>().SingleOrDefaultAsync(plan => plan.Id == id, cancellationToken)
                ?? throw new InvalidOperationException($"Meal plan '{command.MealPlanId}' not found.");
            if (!await authorization.CanAccessFamilyAsync(command.RequestedByUserId, plan.FamilyId.Value, cancellationToken))
                throw new UnauthorizedAccessException("Access to this family is denied.");

            plan.Activate(DateTime.UtcNow);
            await events.WriteAsync([plan], cancellationToken);
            plan.ClearDomainEvents();
            return new MealPlanStatusResponse(plan.Id.Value, plan.Status.ToString());
        }
    }
}
