namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramQuestion(string? Capability, DateOnly From, DateOnly To, bool IsAction,
    bool NeedsInference, string? Clarification, bool HasExplicitPeriod = false, bool PendingShopping = false,
    bool RequestsHerd = false, bool ListCatalog = false, bool PropertiesOnly = false);
