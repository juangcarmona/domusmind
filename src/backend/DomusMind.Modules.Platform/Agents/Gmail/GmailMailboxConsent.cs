using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed class GmailMailboxConsent(
    PlatformDbContext db, GmailMailboxOwnership ownership, GmailOAuthClient oauth,
    IOptions<GmailOAuthOptions> options, IDataProtectionProvider protection, TimeProvider clock)
{
    internal const string RefreshPurpose = "DomusMind.Platform.Gmail.Refresh.v1";
    private readonly IDataProtector _verifiers = protection.CreateProtector("DomusMind.Platform.Gmail.Pkce.v1");
    private readonly IDataProtector _tokens = protection.CreateProtector(RefreshPurpose);

    internal async Task<CallResult<GmailAuthorizationResponse>> StartAsync(Guid account, string? callback, CancellationToken ct)
    {
        if (await ownership.FindAdultAsync(account, ct) is not { } owner)
            return CallResult<GmailAuthorizationResponse>.Failed(CallStatus.Forbidden);
        if (!options.Value.IsConfigured)
            return CallResult<GmailAuthorizationResponse>.Failed(CallStatus.Unavailable);
        if (callback is null || !options.Value.AllowsCallback(callback))
            return CallResult<GmailAuthorizationResponse>.Failed(CallStatus.Invalid);

        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var now = clock.GetUtcNow();
        await db.Set<GmailConsent>().Where(row => row.ExpiresAt <= now).ExecuteDeleteAsync(ct);
        db.Add(new GmailConsent
        {
            StateHash = Hash(state), HouseholdId = owner.HouseholdId, MemberId = owner.MemberId,
            OwnerAccountId = owner.AccountId, RedirectUri = callback, ProtectedVerifier = _verifiers.Protect(verifier),
            ExpiresAt = now.AddMinutes(10),
        });
        await db.SaveChangesAsync(ct);
        return CallResult<GmailAuthorizationResponse>.Ok(new GmailAuthorizationResponse(oauth.AuthorizationUrl(callback, state, challenge)));
    }

    internal async Task<CallResult<GmailMailboxResponse>> CompleteAsync(Guid account, ConnectGmailRequest request, CancellationToken ct)
    {
        if (await ownership.FindAdultAsync(account, ct) is not { } owner)
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Forbidden);
        if (!options.Value.IsConfigured)
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Unavailable);
        if (request.RedirectUri is not { } callback || !options.Value.AllowsCallback(callback) ||
            request.State is not { Length: 43 } state || string.IsNullOrWhiteSpace(request.AuthorizationCode))
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Invalid);

        var key = Hash(state);
        var now = clock.GetUtcNow();
        var pending = db.Set<GmailConsent>().Where(row => row.StateHash == key && row.HouseholdId == owner.HouseholdId
            && row.MemberId == owner.MemberId && row.OwnerAccountId == account && row.RedirectUri == callback && row.ExpiresAt > now);
        var encrypted = await pending.Select(row => row.ProtectedVerifier).SingleOrDefaultAsync(ct);
        if (encrypted is null || await pending.ExecuteDeleteAsync(ct) != 1)
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Invalid);

        GmailOAuthGrant? grant;
        try { grant = await oauth.ExchangeAsync(request.AuthorizationCode, callback, _verifiers.Unprotect(encrypted), ct); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return CallResult<GmailMailboxResponse>.Failed(CallStatus.Unavailable); }
        catch (CryptographicException) { return CallResult<GmailMailboxResponse>.Failed(CallStatus.Invalid); }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        { return CallResult<GmailMailboxResponse>.Failed(CallStatus.Unavailable); }

        if (grant is null)
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Invalid);
        if (await ownership.FindAdultAsync(account, ct) != owner)
            return CallResult<GmailMailboxResponse>.Failed(CallStatus.Forbidden);

        var mailbox = await ownership.Mailboxes(owner).SingleOrDefaultAsync(row => row.GoogleSubject == grant.Subject, ct);
        if (mailbox is null)
        {
            mailbox = new GmailMailbox
            {
                Id = Guid.NewGuid(), HouseholdId = owner.HouseholdId, MemberId = owner.MemberId,
                OwnerAccountId = account, GoogleSubject = grant.Subject,
            };
            db.Add(mailbox);
        }

        mailbox.Address = grant.Email;
        mailbox.ProtectedRefreshToken = _tokens.Protect(grant.RefreshToken);
        mailbox.Revision = Guid.NewGuid();
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return CallResult<GmailMailboxResponse>.Failed(CallStatus.Conflict); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_gmail_mailbox_google_subject" })
        { return CallResult<GmailMailboxResponse>.Failed(CallStatus.Conflict); }

        return CallResult<GmailMailboxResponse>.Ok(new GmailMailboxResponse(mailbox.Id, mailbox.Address));
    }

    private static string Hash(string state) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(state)));
}
