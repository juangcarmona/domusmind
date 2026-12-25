namespace DomusMind.Modules.Chats.Contracts;

/// <summary>Reads Chat data that Inbox needs when it stages an assistant proposal.</summary>
public interface IChatSourceReader
{
    /// <summary>True when the thread exists and is the household thread.</summary>
    Task<bool> IsHouseholdThreadAsync(Guid threadId, CancellationToken cancellationToken);

    /// <summary>The text of a Chat message, or null when it does not exist.</summary>
    Task<string?> GetMessageTextAsync(Guid messageId, CancellationToken cancellationToken);
}
