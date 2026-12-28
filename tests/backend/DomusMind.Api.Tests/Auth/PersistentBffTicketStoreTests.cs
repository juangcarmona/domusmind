using System.Security.Claims;
using DomusMind.Api.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;

namespace DomusMind.Api.Tests.Auth;

public sealed class PersistentBffTicketStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "domusmind-tickets-" + Guid.NewGuid().ToString("N"));
    private readonly TestTime _time = new();
    private PersistentBffTicketStore Store() => new(Path.Combine(_root, "sessions"),
        DataProtectionProvider.Create(new DirectoryInfo(Path.Combine(_root, "keys"))), _time);

    private AuthenticationTicket Ticket() => new(new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, "persisted-household-user")], "test")),
        new AuthenticationProperties { ExpiresUtc = _time.GetUtcNow().AddDays(30) }, "test");

    [Fact]
    public async Task RecreatedStoreRecoversOnlyAnEncryptedUnexpiredServerTicket()
    {
        var key = await Store().StoreAsync(Ticket());
        var bytes = await File.ReadAllBytesAsync(Path.Combine(_root, "sessions", key + ".ticket"));
        Assert.DoesNotContain("persisted-household-user", System.Text.Encoding.UTF8.GetString(bytes));
        var restored = await Store().RetrieveAsync(key);
        Assert.Equal("persisted-household-user", restored?.Principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(_time.GetUtcNow().AddDays(30), restored?.Properties.ExpiresUtc);
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(Path.Combine(_root, "sessions", key + ".ticket")));
    }

    [Fact]
    public async Task FixedExpiryAndLogoutRemainEffectiveAfterRestart()
    {
        var store = Store();
        var expired = await store.StoreAsync(Ticket());
        _time.Now = _time.Now.AddDays(30);
        Assert.Null(await store.RetrieveAsync(expired));
        Assert.False(File.Exists(Path.Combine(_root, "sessions", expired + ".ticket")));
        var removed = await store.StoreAsync(Ticket());
        await store.RemoveAsync(removed);
        await store.RenewAsync(removed, Ticket());
        Assert.Null(await Store().RetrieveAsync(removed));
    }

    [Fact]
    public async Task TamperedTicketsAndKeysOutsideTheSessionDirectoryAreRejected()
    {
        var store = Store();
        var key = await store.StoreAsync(Ticket());
        await File.WriteAllBytesAsync(Path.Combine(_root, "sessions", key + ".ticket"), [1, 2, 3]);
        Assert.Null(await store.RetrieveAsync(key));
        Assert.Null(await store.RetrieveAsync("../keys/secret"));
        await store.RemoveAsync("../keys/secret");
    }

    [Fact]
    public async Task MissingExpiryCannotCreateAnUnboundedPersistentSession()
    {
        var ticket = Ticket(); ticket.Properties.ExpiresUtc = null;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Store().StoreAsync(ticket));
        Assert.Throws<InvalidOperationException>(() => new PersistentBffTicketStore("relative-path",
            new EphemeralDataProtectionProvider()));
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); }
    private sealed class TestTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 17, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
