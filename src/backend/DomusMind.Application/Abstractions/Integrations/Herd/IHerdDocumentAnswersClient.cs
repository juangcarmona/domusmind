namespace DomusMind.Application.Abstractions.Integrations.Herd;

public interface IHerdDocumentAnswersClient
{
    bool PersonalQuestionsEnabled => true;
    Task<HerdDocumentAnswer?> AnswerAsync(HerdDocumentAnswerInput input, CancellationToken ct);
}

public sealed record HerdDocumentEvidence(string Id, string Text);

public enum HerdDocumentAudienceKind
{
    Personal,
    TelegramGroup,
}

public sealed record HerdDocumentAnswerInput(Guid HouseholdId, Guid AudienceId, string Question, string Locale,
    IReadOnlyList<HerdDocumentEvidence> Evidence, HerdDocumentAudienceKind AudienceKind = HerdDocumentAudienceKind.Personal);

public sealed record HerdDocumentQuote(string EvidenceId, string Text);

public sealed record HerdDocumentAnswer(string Status, IReadOnlyList<HerdDocumentQuote> Quotes, string Model,
    string ExecutionId);

public static class HerdDocumentAnswerLimits
{
    public const int QuestionBytes = 2 * 1024;
    public const int EvidenceCount = 6;
    public const int EvidenceBytes = 12 * 1024;
    public const int QuoteCount = 4;
    public const int QuoteBytes = 320;
}
