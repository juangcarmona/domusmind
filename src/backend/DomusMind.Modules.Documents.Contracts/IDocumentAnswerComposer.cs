namespace DomusMind.Modules.Documents.Contracts;

public interface IDocumentAnswerComposer
{
    bool IsAvailable { get; }

    bool PersonalQuestionsEnabled { get; }

    Task<DocumentAnswerDraft?> ComposeAsync(string question, string locale, IReadOnlyList<DocumentEvidenceExcerpt> excerpts,
        CancellationToken cancellationToken);
}
