using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// Process-local keys deliberately do not survive restart, DataProtection or database backup.
public sealed class TelegramTransientBodies(TimeProvider clock) : ITelegramTransientBodies, IDisposable
{
    private readonly ConcurrentDictionary<(Guid, string), Key> _keys = new();
    public byte[] Protect(Guid executionId, string purpose, string body, DateTime expiresAtUtc)
    {
        if (expiresAtUtc <= clock.GetUtcNow().UtcDateTime) throw new InvalidOperationException("Payload expired.");
        var key = new Key(RandomNumberGenerator.GetBytes(32), DatabasePrecision(expiresAtUtc));
        if (!_keys.TryAdd((executionId, purpose), key)) { key.Dispose(); throw new InvalidOperationException("Payload already protected."); }
        lock (key)
        {
            if (key.Disposed) throw new InvalidOperationException("Payload key destroyed.");
            var plaintext = Encoding.UTF8.GetBytes(body);
            try
            {
                var result = new byte[28 + plaintext.Length];
                RandomNumberGenerator.Fill(result.AsSpan(0, 12));
                using var aes = new AesGcm(key.Bytes, 16);
                aes.Encrypt(result.AsSpan(0, 12), plaintext, result.AsSpan(28), result.AsSpan(12, 16), Aad(executionId, purpose));
                return result;
            }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
        }
    }
    public string? Read(Guid executionId, string purpose, byte[]? ciphertext, DateTime expiresAtUtc)
    {
        if (expiresAtUtc <= clock.GetUtcNow().UtcDateTime) { Forget(executionId); return null; }
        if (ciphertext is null || ciphertext.Length < 28 || !_keys.TryGetValue((executionId, purpose), out var key)) return null;
        lock (key)
        {
            if (key.Disposed || key.ExpiresAtUtc != DatabasePrecision(expiresAtUtc)) return null;
            var plain = new byte[ciphertext.Length - 28];
            try
            {
                using var aes = new AesGcm(key.Bytes, 16);
                aes.Decrypt(ciphertext.AsSpan(0, 12), ciphertext.AsSpan(28), ciphertext.AsSpan(12, 16), plain, Aad(executionId, purpose));
                return Encoding.UTF8.GetString(plain);
            }
            catch (CryptographicException) { return null; }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
    }
    public void Forget(Guid executionId, string purpose)
    { if (_keys.TryRemove((executionId, purpose), out var key)) key.Dispose(); }
    public void Forget(Guid executionId)
    {
        foreach (var pair in _keys.Keys.Where(x => x.Item1 == executionId))
            if (_keys.TryRemove(pair, out var key)) key.Dispose();
    }
    public void SweepExpired()
    {
        foreach (var pair in _keys.Where(x => x.Value.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime))
            if (_keys.TryRemove(pair.Key, out var key)) key.Dispose();
    }
    public void Dispose() { foreach (var id in _keys.Keys.Select(x => x.Item1).Distinct()) Forget(id); }
    private static DateTime DatabasePrecision(DateTime value) => new(value.Ticks - value.Ticks % 10, DateTimeKind.Utc);
    private static byte[] Aad(Guid id, string purpose) => Encoding.UTF8.GetBytes(id.ToString("N") + ":" + purpose);
    private sealed class Key(byte[] bytes, DateTime expiry) : IDisposable
    {
        public byte[] Bytes { get; } = bytes;
        public DateTime ExpiresAtUtc { get; } = expiry;
        public bool Disposed { get; private set; }
        public void Dispose() { lock (this) { CryptographicOperations.ZeroMemory(Bytes); Disposed = true; } }
    }
}
