using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class PostChatMessage
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(ChatAccess.Route + "/{threadId:guid}/messages", async (Guid threadId,
            PostChatMessageRequest request, ICurrentUser currentUser, ICommandDispatcher commands,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
            {
                var posted = await commands.Dispatch(new Command(threadId, request.Text, currentUser.UserId.Value), ct);
                ChatMessageModel? assistantResponse = null;
                var assistantUnavailable = false;
                if (posted.AssistantRequested)
                {
                    try
                    {
                        assistantResponse = await commands.Dispatch(new AnswerAssistantQuestion.Command(
                            posted.Message.ChatMessageId, currentUser.UserId.Value), ct);
                    }
                    catch (ChatAssistantUnavailableException) { assistantUnavailable = true; }
                }

                return Results.Json(new PostChatMessageResponse(posted.Message, assistantResponse, assistantUnavailable),
                    statusCode: StatusCodes.Status201Created);
            });
        }).Produces<PostChatMessageResponse>(StatusCodes.Status201Created).Produces(StatusCodes.Status400BadRequest)
          .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound)
          .RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Command(Guid ChatThreadId, string Text, Guid UserId) : ICommand<Result>;

    internal sealed record Result(ChatMessageModel Message, Guid FamilyId, bool AssistantRequested);

    internal sealed class Handler(ChatsDbContext db, IEventLogWriter events, IHouseholdReader household,
        IFamilyAuthorizationService auth) : ICommandHandler<Command, Result>
    {
        public async Task<Result> Handle(Command command, CancellationToken ct)
        {
            var thread = await db.Threads.Include(x => x.Participants)
                .SingleOrDefaultAsync(x => x.Id == ChatThreadId.From(command.ChatThreadId), ct)
                ?? throw new KeyNotFoundException("Chat thread was not found.");
            await ChatAccess.RequireFamilyAccessAsync(auth, command.UserId, thread.FamilyId.Value, ct);
            var roster = await ChatAccess.RequireHouseholdAsync(household, thread.FamilyId.Value, ct);
            var member = roster.SingleOrDefault(x => x.AuthUserId == command.UserId);
            if (member is null || !thread.Participants.Any(x => x.MemberId == member.Id))
                throw new UnauthorizedAccessException();

            var message = ChatMessage.PostMember(ChatMessageId.New(), thread.Id.Value, thread.FamilyId,
                member.Id, command.Text ?? string.Empty, DateTime.UtcNow);
            db.Messages.Add(message);
            await events.WriteAsync([message], ct);
            message.ClearDomainEvents();
            var model = new ChatMessageModel(message.Id.Value, thread.Id.Value, member.Id,
                "Member", member.DisplayName, message.Text, null, message.CreatedAtUtc);
            var invokesAssistant = ChatAssistantInvocation.IsExplicit(command.Text ?? string.Empty);
            return new Result(model, thread.FamilyId.Value, invokesAssistant);
        }
    }
}
