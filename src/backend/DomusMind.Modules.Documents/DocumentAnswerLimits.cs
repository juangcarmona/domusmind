namespace DomusMind.Modules.Documents;

/// <summary>How much a question about documents may send to the local model, and how much it may quote.</summary>
internal static class DocumentAnswerLimits
{
    public const int QuestionBytes = 2 * 1024;
    public const int EvidenceCount = 6;
    public const int EvidenceBytes = 12 * 1024;
    public const int QuoteCount = 4;
    public const int QuoteBytes = 320;
}
