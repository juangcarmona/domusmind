using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record CreateTelegramReadGrantCommand(Guid FamilyId, Guid UserId, CreateTelegramReadGrantRequest Request)
    : ICommand<TelegramMutationResult>;
public sealed record RevokeTelegramReadGrantCommand(Guid FamilyId, Guid UserId) : ICommand<TelegramMutationResult>;
public sealed record GetTelegramReadSettingsQuery(Guid FamilyId, Guid UserId) : IQuery<TelegramReadSettings>;
