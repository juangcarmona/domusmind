using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Calendar;

internal static class AddTimelineNote
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/events/timeline-notes", async (AddTimelineNoteRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var note = await commands.Dispatch(new Command(request.FamilyId, request.Text, request.Date, user.UserId!.Value), ct);
                return Results.Created($"/api/events/timeline-notes/{note.TimelineNoteId}", note);
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<TimelineNoteItem>(StatusCodes.Status201Created);

    internal sealed record Command(Guid FamilyId, string Text, DateOnly Date, Guid RequestedByUserId)
        : ICommand<TimelineNoteItem>;

    internal sealed class Handler(CalendarDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService auth) : ICommandHandler<Command, TimelineNoteItem>
    {
        public async Task<TimelineNoteItem> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!await auth.CanAccessFamilyAsync(command.RequestedByUserId, command.FamilyId, cancellationToken))
                throw new UnauthorizedAccessException();
            var note = TimelineNote.Create(TimelineNoteId.New(), FamilyId.From(command.FamilyId), command.Date, command.Text);
            db.Set<TimelineNote>().Add(note);
            await events.WriteAsync([note], cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            note.ClearDomainEvents();
            return new TimelineNoteItem(note.Id.Value, note.Text, note.Date.ToString("yyyy-MM-dd"), note.CreatedAtUtc);
        }
    }
}
