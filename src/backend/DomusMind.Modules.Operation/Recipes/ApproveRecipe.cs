using System.Globalization;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>
/// The operator approves the version whose plan they read, on that machine, with its daily hour if they want one. The plan has
/// to be recent. The approval replaces the one of an earlier version of the same recipe.
/// </summary>
internal static class ApproveRecipe
{
    private static readonly TimeSpan PlanLifetime = TimeSpan.FromHours(24);

    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/recipes/runs/{runId:guid}/approval", (Guid runId, ApproveRecipeBody body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () => Results.Json(await dispatcher.Dispatch(new Command(runId, body.RunAt), cancellationToken),
                statusCode: StatusCodes.Status201Created))).Produces<RecipeApproved>(StatusCodes.Status201Created);

    /// <param name="RunAt">The hour of the daily run in the time of the household, as HH:mm, or nothing to run it only by hand.</param>
    internal sealed record ApproveRecipeBody(string? RunAt);

    internal sealed record Command(Guid RunId, string? RunAt) : ICommand<RecipeApproved>;

    internal sealed record RecipeApproved(Guid ApprovalId, DateTimeOffset? NextRunAt);

    internal sealed class Handler(OperationDbContext db, TimeProvider time, ICurrentUser user, IUserFamilyAccessReader access, IHouseholdReader households)
        : ICommandHandler<Command, RecipeApproved>
    {
        public async Task<RecipeApproved> Handle(Command command, CancellationToken cancellationToken)
        {
            TimeOnly? runAt = null;
            if (command.RunAt is not null)
                runAt = TimeOnly.TryParseExact(command.RunAt, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                    ? parsed : throw new OperationException(OperationCodes.RecipeScheduleInvalid);
            var approver = user.UserId ?? throw new OperationException(OperationCodes.RecipeNotApproved);
            var now = time.GetUtcNow();
            var plan = await db.RecipeRuns.SingleOrDefaultAsync(r => r.Id == command.RunId && !r.Applies, cancellationToken)
                ?? throw new OperationException(OperationCodes.RequestNotFound);
            if (plan.Outcome != RecipeOutcomes.Succeeded || now - plan.CompletedAt > PlanLifetime) throw new OperationException(OperationCodes.RecipePlanNeeded);
            var recipe = (await RecipeAuthority.InstalledAsync(db, plan.NodeId, cancellationToken)).Recipes
                .SingleOrDefault(r => r.Folder == plan.Folder && r.Digest == plan.Digest) ?? throw new OperationException(OperationCodes.RecipePlanNeeded);

            var family = await access.GetFamilyIdForUserAsync(approver, cancellationToken);
            var zone = family is { } id ? (await households.GetSettingsAsync(id, cancellationToken))?.TimeZoneId : null;
            await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
            foreach (var earlier in await db.RecipeApprovals.Where(a => a.NodeId == plan.NodeId && a.Recipe == recipe.Name && a.EndedAt == null).ToListAsync(cancellationToken))
                (earlier.EndedAt, earlier.NextRunAt) = (now, null);
            await db.SaveChangesAsync(cancellationToken);
            var approval = new RecipeApproval
            {
                Id = Guid.NewGuid(), NodeId = plan.NodeId, Folder = recipe.Folder, Recipe = recipe.Name, Version = recipe.Version, Title = recipe.Title,
                Digest = recipe.Digest, MaximumChanges = recipe.MaximumChanges, RunAt = runAt,
                TimeZoneId = zone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _) ? zone : "UTC",
                ApprovedBy = approver, FamilyId = family, ApprovedAt = now,
            };
            approval.Schedule(now);
            db.RecipeApprovals.Add(approval);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new(approval.Id, approval.NextRunAt);
        }
    }
}
