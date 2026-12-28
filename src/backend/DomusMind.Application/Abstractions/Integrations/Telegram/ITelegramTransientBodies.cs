namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramTransientBodies
{
    byte[] Protect(Guid executionId, string purpose, string body, DateTime expiresAtUtc);
    string? Read(Guid executionId, string purpose, byte[]? ciphertext, DateTime expiresAtUtc);
    void Forget(Guid executionId);
    void Forget(Guid executionId, string purpose);
}
