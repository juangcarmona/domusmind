using System.Security.Cryptography;
using System.Text;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramOwlSubject(Guid HouseholdId, Guid PairingId, Guid ActorId)
{
    public static TelegramOwlSubject From(TelegramExecutionRecord execution)
    {
        var scope = FormattableString.Invariant(
            $"telegram-owl/1:{execution.BindingId:D}:{execution.BindingRevision}:{execution.PairingGeneration}");
        return new(execution.FamilyId, execution.PairingId,
            new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(scope)).AsSpan(0, 16)));
    }
}

public sealed record TelegramOwlChoice(Guid TurnId, Guid TopicId);
public sealed record TelegramOwlTarget(Guid TopicId, Guid ResourceId, string Name);
public sealed record TelegramOwlTurn(Guid Id, string Status, TelegramFamilyIntent? Intent, TelegramOwlTarget? Target,
    TelegramOwlTarget[] Choices, string? Reason);

public sealed record TelegramOwlCompletion(Guid TurnId, DateTime StartedAtUtc, string Outcome,
    Guid? ResourceId = null, string? ResourceName = null);

public interface ITelegramOwlCoordinator
{
    Task<TelegramOwlTurn?> TurnAsync(TelegramOwlSubject subject, Guid turnId, string text, DateOnly? date,
        IReadOnlyList<string> allowedIntents, Guid? replyToReceiptId, TelegramOwlChoice? choice, CancellationToken ct);
    Task<bool> AcknowledgeAsync(TelegramOwlSubject subject, Guid turnId, Guid receiptId, string outcome,
        Guid? resourceId, string? resourceName, CancellationToken ct);
}
