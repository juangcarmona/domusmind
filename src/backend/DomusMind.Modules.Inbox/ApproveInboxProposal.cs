using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Calendar;
using DomusMind.Application.Features.Inbox;
using DomusMind.Application.Features.Tasks;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class ApproveInboxProposal
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/inbox/{id:guid}/proposals/{proposalId:guid}/approve",
            async (Guid id, Guid proposalId, ICurrentUser user, IQueryDispatcher queries,
                ICommandDispatcher commands, CancellationToken ct) =>
            {
                try
                {
                    var userId = user.UserId!.Value;
                    var item = await queries.Dispatch(new GetInboxItem.Query(id, userId), ct);
                    var proposal = item?.Proposals.SingleOrDefault(x => x.ProposalId == proposalId && x.Status == "Pending");
                    if (item is null || proposal is null) return Results.NotFound();
                    var error = ValidateProposal(proposal);
                    if (error is not null) return Results.BadRequest(new { error });
                    return Results.Ok(await commands.Dispatch(new Command(id, proposalId, userId), ct));
                }
                catch (UnauthorizedAccessException) { return Results.Forbid(); }
                catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
                catch (CalendarException ex) { return CalendarError(ex); }
                catch (TasksException ex) { return TaskError(ex); }
            })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<InboxItemModel>(StatusCodes.Status200OK);

    private static string? ValidateProposal(InboxProposalModel p) => p.Type switch
    {
        "Plan" when p.Date is null || p.EndDate is null => "Refine this Plan with a start and end date before approving it.",
        "Reminder" when !p.TargetPlanId.HasValue || !p.ReminderMinutesBefore.HasValue => "Refine this Reminder with a Plan and an offset before approving it.",
        "TimelineNote" when p.Date is null => "Refine this Timeline Note with a date before approving it.",
        "PlanUpdate" when !p.TargetPlanId.HasValue => "Refine this Plan update with a Plan before approving it.",
        "ListItemAdd" when !p.TargetListId.HasValue => "Refine this List Item proposal with a List before approving it.",
        "ListItemUpdate" when !p.TargetListId.HasValue || !p.TargetItemId.HasValue => "Refine this List Item update with a List and item before approving it.",
        _ => null
    };

    private static IResult CalendarError(CalendarException ex) => ex.Code switch
    {
        CalendarErrorCode.EventNotFound or CalendarErrorCode.ParticipantNotFound or CalendarErrorCode.ReminderOffsetNotFound => Results.NotFound(new { error = ex.Message }),
        CalendarErrorCode.AccessDenied => Results.Forbid(),
        CalendarErrorCode.InvalidInput => Results.BadRequest(new { error = ex.Message }),
        _ => Results.Conflict(new { error = ex.Message })
    };

    private static IResult TaskError(TasksException ex) => ex.Code switch
    {
        TasksErrorCode.TaskNotFound or TasksErrorCode.RoutineNotFound => Results.NotFound(new { error = ex.Message }),
        TasksErrorCode.AccessDenied => Results.Forbid(),
        TasksErrorCode.InvalidInput => Results.BadRequest(new { error = ex.Message }),
        _ => Results.Conflict(new { error = ex.Message })
    };

    internal sealed record Command(Guid InboxItemId, Guid ProposalId, Guid UserId) : ICommand<InboxItemModel>;

    internal sealed class Handler(InboxDbContext db, IEventLogWriter events, IFamilyAuthorizationService auth)
        : ICommandHandler<Command, InboxItemModel>
    {
        public async Task<InboxItemModel> Handle(Command command, CancellationToken ct)
        {
            var item = await db.Set<InboxItem>().Include(x => x.Proposals)
                .SingleOrDefaultAsync(x => x.Id == InboxItemId.From(command.InboxItemId), ct)
                ?? throw new KeyNotFoundException("Inbox item was not found.");
            if (!await auth.CanAccessFamilyAsync(command.UserId, item.FamilyId.Value, ct))
                throw new UnauthorizedAccessException();
            item.BeginApproval(command.ProposalId, command.UserId);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return InboxMapping.Map(item);
        }
    }
}
