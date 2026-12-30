using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record GetTelegramSharedAgendaQuery(Guid FamilyId, Guid UserId, string? PreviewAtLocal = null)
    : IQuery<TelegramSharedAgendaSettings>;

public sealed record SaveTelegramSharedAgendaCommand(Guid FamilyId, Guid UserId, SaveTelegramSharedAgendaRequest Request)
    : ICommand<TelegramMutationResult>;

public sealed record AllowTelegramAssistantCommand(Guid FamilyId, Guid UserId, AllowTelegramAssistantRequest Request)
    : ICommand<TelegramMutationResult>;

public sealed record RevokeTelegramSharedAgendaCommand(Guid FamilyId, Guid UserId, RevokeTelegramSharedAgendaRequest Request)
    : ICommand<TelegramMutationResult>;


public sealed record ReplaceTelegramAgendaPublicationCommand(Guid FamilyId, Guid UserId, ReplaceTelegramAgendaPublicationRequest Request)
    : ICommand<TelegramMutationResult>;
