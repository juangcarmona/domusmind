using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record CreateTelegramPublicationCommand(Guid FamilyId, Guid UserId, TelegramPublicationRequest Request) : ICommand<TelegramMutationResult>;
public sealed record UpdateTelegramPublicationCommand(Guid FamilyId, Guid UserId, Guid JobId, TelegramPublicationRequest Request) : ICommand<TelegramMutationResult>;
public sealed record EnableTelegramPublicationCommand(Guid FamilyId, Guid UserId, Guid JobId, EnableTelegramPublicationRequest Request) : ICommand<TelegramMutationResult>;
public sealed record PauseTelegramPublicationCommand(Guid FamilyId, Guid UserId, Guid JobId, long ExpectedRevision) : ICommand<TelegramMutationResult>;
public sealed record RevokeTelegramPublicationCommand(Guid FamilyId, Guid UserId, Guid JobId, long ExpectedRevision) : ICommand<TelegramMutationResult>;
public sealed record GetTelegramPublicationsQuery(Guid FamilyId, Guid UserId) : IQuery<TelegramPublicationsResponse>;
