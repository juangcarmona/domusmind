using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

namespace DomusMind.Api.Auth;

/// <summary>Single-instance encrypted server-held sessions with a fixed ticket expiry.</summary>
public sealed class PersistentBffTicketStore : ITicketStore
{
    private readonly string _directory;
    private readonly IDataProtector _protector;
    private readonly TimeProvider _time;
    private int _writes;
    private readonly SemaphoreSlim _changes = new(1, 1);

    public PersistentBffTicketStore(string directory, IDataProtectionProvider protection, TimeProvider? time = null)
    {
        if (!Path.IsPathFullyQualified(directory))
            throw new InvalidOperationException("Bff:SessionDirectory must be an absolute private directory.");
        _directory = directory;
        _protector = protection.CreateProtector("DomusMind.Bff.ServerHeldTicket.v1");
        _time = time ?? TimeProvider.System;
        Directory.CreateDirectory(_directory);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(_directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        RemoveExpiredTickets();
    }

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = Guid.NewGuid().ToString("N");
        await _changes.WaitAsync();
        try { await WriteAsync(key, ticket); }
        finally { _changes.Release(); }
        CleanupOccasionally();
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        if (!ValidKey(key)) return;
        await _changes.WaitAsync();
        try
        {
            if (File.Exists(TicketPath(key))) await WriteAsync(key, ticket);
        }
        finally { _changes.Release(); }
        CleanupOccasionally();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!ValidKey(key)) return null;
        try
        {
            var bytes = await File.ReadAllBytesAsync(TicketPath(key));
            var ticket = TicketSerializer.Default.Deserialize(_protector.Unprotect(bytes));
            if (ticket?.Properties.ExpiresUtc is { } expires && expires > _time.GetUtcNow())
                return ticket;
        }
        catch (FileNotFoundException) { return null; }
        catch (System.Security.Cryptography.CryptographicException) { }
        catch (FormatException) { }
        await RemoveAsync(key);
        return null;
    }

    public async Task RemoveAsync(string key)
    {
        if (!ValidKey(key)) return;
        await _changes.WaitAsync();
        try { File.Delete(TicketPath(key)); }
        finally { _changes.Release(); }
    }

    private async Task WriteAsync(string key, AuthenticationTicket ticket)
    {
        if (ticket.Properties.ExpiresUtc is null)
            throw new InvalidOperationException("Persistent BFF tickets require a fixed expiry.");
        var temporary = Path.Combine(_directory, "." + Guid.NewGuid().ToString("N"));
        try
        {
            await File.WriteAllBytesAsync(temporary, _protector.Protect(TicketSerializer.Default.Serialize(ticket)));
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.Move(temporary, TicketPath(key), overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    private void CleanupOccasionally()
    {
        if (Interlocked.Increment(ref _writes) % 64 == 0) RemoveExpiredTickets();
    }

    private void RemoveExpiredTickets()
    {
        foreach (var path in Directory.EnumerateFiles(_directory, "*.ticket"))
            RetrieveAsync(Path.GetFileNameWithoutExtension(path)).GetAwaiter().GetResult();
    }

    private string TicketPath(string key) => Path.Combine(_directory, key + ".ticket");
    private static bool ValidKey(string key) => Guid.TryParseExact(key, "N", out _);
}
