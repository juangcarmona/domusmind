using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record PairTelegramGroupCommand(Guid FamilyId, Guid UserId, string ChatId)
    : ICommand<TelegramMutationResult>;
public sealed record DisconnectTelegramGroupCommand(Guid FamilyId, Guid UserId)
    : ICommand<TelegramMutationResult>;
public sealed record AttestTelegramAudienceCommand(Guid FamilyId, Guid UserId, IReadOnlyList<Guid> BindingIds)
    : ICommand<TelegramMutationResult>;
public sealed record BeginTelegramIdentityCommand(Guid FamilyId, Guid UserId)
    : ICommand<TelegramChallengeIssued>;
public sealed record ConfirmTelegramIdentityCommand(Guid FamilyId, Guid UserId, Guid ChallengeId)
    : ICommand<TelegramMutationResult>;
public sealed record RevokeTelegramIdentityCommand(Guid FamilyId, Guid UserId)
    : ICommand<TelegramMutationResult>;
public sealed record GetTelegramIntegrationQuery(Guid FamilyId, Guid UserId)
    : IQuery<TelegramIntegrationStatus>;

// Internal application input from the sole trusted Bot API ingress; never exposed as an HTTP action.
public sealed record ObserveTelegramIdentityCommand(long BotId, long ChatId, long TelegramUserId,
    long UpdateId, string Nonce, bool IsOriginalText, bool IsBot, bool IsForwarded, bool IsAnonymous)
    : ICommand<bool>;
