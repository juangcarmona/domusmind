namespace DomusMind.Modules.Knowledge.Indexing;

/// <summary>A chunk of extracted text and the place it came from, before it has an embedding.</summary>
internal sealed record PassageDraft(string Place, string Text);

/// <summary>Raised when the embedding model cannot answer while indexing. Nothing is written; the work is retryable.</summary>
internal sealed class EmbeddingUnavailableException(string message) : Exception(message);
