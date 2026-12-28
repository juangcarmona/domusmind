using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class CreateChatThread
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(ChatAccess.Route, async (CreateChatThreadRequest request, ICurrentUser currentUser,
            ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
            {
                var thread = await commands.Dispatch(new Command(request.FamilyId, request.Title, request.Kind,
                    request.ParticipantMemberIds, currentUser.UserId.Value), ct);
                return Results.Created($"{ChatAccess.Route}/{thread.ChatThreadId}", thread);
            });
        }).Produces<ChatThreadModel>(StatusCodes.Status201Created).Produces(StatusCodes.Status400BadRequest)
          .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound)
          .RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Command(Guid FamilyId, string Title, string Kind,
        IReadOnlyList<Guid> ParticipantMemberIds, Guid UserId) : ICommand<ChatThreadModel>;

    internal sealed class Handler(ChatsDbContext db, IEventLogWriter events, IHouseholdReader household,
        IFamilyAuthorizationService auth) : ICommandHandler<Command, ChatThreadModel>
    {
        public async Task<ChatThreadModel> Handle(Command command, CancellationToken ct)
        {
            await ChatAccess.RequireFamilyAccessAsync(auth, command.UserId, command.FamilyId, ct);

            var familyId = FamilyId.From(command.FamilyId);
            var roster = await ChatAccess.RequireHouseholdAsync(household, command.FamilyId, ct);
            var creator = roster.SingleOrDefault(x => x.AuthUserId == command.UserId)
                ?? throw new UnauthorizedAccessException();
            var members = roster.Select(x => x.Id).ToHashSet();
            var requestedParticipants = command.ParticipantMemberIds.Append(creator.Id).Distinct().ToArray();
            if (requestedParticipants.Any(x => !members.Contains(x)))
                throw new ArgumentException("Every chat participant must belong to this household.");
            var participants = command.Kind == "Household" ? members.ToArray() : requestedParticipants;

            var thread = ChatThread.Create(ChatThreadId.New(), familyId, command.Title, command.Kind,
                creator.Id, participants, DateTime.UtcNow);
            db.Threads.Add(thread);
            await events.WriteAsync([thread], ct);
            thread.ClearDomainEvents();
            return new ChatThreadModel(thread.Id.Value, familyId.Value, thread.Title, thread.Kind,
                thread.CreatedByMemberId, participants, thread.CreatedAtUtc);
        }
    }
}
