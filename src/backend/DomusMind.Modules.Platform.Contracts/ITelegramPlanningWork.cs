namespace DomusMind.Modules.Platform.Contracts;

public enum TelegramPlanningPurpose { FamilyAction, HomeRead }

public sealed record TelegramPlanningScope(Guid ExecutionId, Guid HouseholdId, Guid PairingId,
    TelegramPlanningPurpose Purpose = TelegramPlanningPurpose.FamilyAction);
public sealed record TelegramPlanningInput(TelegramPlanningScope Scope, string Text, DateOnly? HouseholdDate,
    IReadOnlyList<string> AllowedIntents, bool HasCurrentShoppingList, string? LanguageCode = null);

/// <summary>Tool-free interpretation leased to the local agent host. The owning Telegram slice validates the result.</summary>
public interface ITelegramPlanningWork
{
    Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken cancellationToken);
}

/// <summary>Resolves the real actor under the current Telegram execution, binding, pairing and consent.</summary>
public interface ITelegramPlanningAuthority
{
    Task<Guid?> ResolveAsync(TelegramPlanningScope scope, CancellationToken cancellationToken);
}
