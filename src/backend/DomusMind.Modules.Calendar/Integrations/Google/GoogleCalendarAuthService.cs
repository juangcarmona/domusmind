using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Calendar.Integrations.Google;

internal sealed class GoogleCalendarAuthService(
    CalendarDbContext db,
    GoogleCalendarOAuthClient oauth,
    IOptions<GoogleCalendarOptions> options,
    IDataProtectionProvider protection,
    IFamilyAuthorizationService authorization,
    IHouseholdReader members,
    TimeProvider clock) : IExternalCalendarAuthService
{
    private readonly IDataProtector _verifiers = protection.CreateProtector("DomusMind.Calendar.Google.Pkce.v1");
    private readonly IDataProtector _refreshTokens = protection.CreateProtector("DomusMind.Calendar.Google.Refresh.v1");

    public async Task<string?> CreateAuthorizationUrlAsync(Guid familyId, Guid memberId, Guid requestedByUserId,
        string redirectUri, CancellationToken cancellationToken)
    {
        await EnsureAdultOwnerAsync(familyId, memberId, requestedByUserId, cancellationToken);
        if (!options.Value.IsConfigured)
            return null;
        RequireCallback(redirectUri);

        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var now = clock.GetUtcNow().UtcDateTime;
        await db.Set<ExternalCalendarOAuthTransaction>().Where(row => row.ExpiresAtUtc <= now)
            .ExecuteDeleteAsync(cancellationToken);
        db.Add(new ExternalCalendarOAuthTransaction(StateHash(state), requestedByUserId, familyId, memberId,
            redirectUri, _verifiers.Protect(verifier), now.AddMinutes(10)));
        await db.SaveChangesAsync(cancellationToken);

        return oauth.AuthorizationUrl(redirectUri, state, challenge);
    }

    public async Task<ExternalCalendarProviderAccount> ExchangeAuthorizationCodeAsync(string authorizationCode,
        string state, Guid familyId, Guid memberId, Guid requestedByUserId, string redirectUri,
        CancellationToken cancellationToken)
    {
        await EnsureAdultOwnerAsync(familyId, memberId, requestedByUserId, cancellationToken);
        if (!options.Value.IsConfigured)
            throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured.");
        RequireCallback(redirectUri);
        if (string.IsNullOrWhiteSpace(authorizationCode) || string.IsNullOrWhiteSpace(state))
            throw InvalidState();

        var now = clock.GetUtcNow().UtcDateTime;
        var hash = StateHash(state);
        var pending = db.Set<ExternalCalendarOAuthTransaction>().Where(row =>
            row.StateHash == hash && row.FamilyId == familyId && row.MemberId == memberId &&
            row.RequestedByUserId == requestedByUserId && row.RedirectUri == redirectUri && row.ExpiresAtUtc > now);
        var protectedVerifier = await pending.Select(row => row.ProtectedPkceVerifier)
            .SingleOrDefaultAsync(cancellationToken);
        if (protectedVerifier is null || await pending.ExecuteDeleteAsync(cancellationToken) != 1)
            throw InvalidState();

        var verifier = Unprotect(_verifiers, protectedVerifier) ?? throw InvalidState();
        var grant = await oauth.ExchangeAsync(authorizationCode, redirectUri, verifier, cancellationToken);
        await EnsureAdultOwnerAsync(familyId, memberId, requestedByUserId, cancellationToken);
        return new(grant.AccountId, grant.Email, null, _refreshTokens.Protect(grant.RefreshToken), grant.Scope);
    }

    public async Task<string?> GetAccessTokenAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var active = Connections(connectionId).Where(row => row.Status != ExternalCalendarConnectionStatus.Disconnected);
        var connection = await active.Select(row => new
        {
            row.FamilyId,
            row.MemberId,
            Secret = EF.Property<string?>(row, "EncryptedRefreshToken"),
        }).SingleOrDefaultAsync(cancellationToken);

        if (connection?.Secret is not { } encrypted || Unprotect(_refreshTokens, encrypted) is not { } refresh
            || await members.FindMemberAsync(connection.FamilyId.Value, connection.MemberId.Value, cancellationToken)
                is not { Role: "Adult", AuthUserId: not null })
            return null;

        var access = await oauth.RefreshAsync(refresh, cancellationToken);
        if (access is null || !await active.AnyAsync(row =>
            EF.Property<string?>(row, "EncryptedRefreshToken") == encrypted, cancellationToken))
            return null;

        return access;
    }

    public async Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var disconnected = Connections(connectionId).Where(row => row.Status == ExternalCalendarConnectionStatus.Disconnected);
        var encrypted = await disconnected.Select(row => EF.Property<string?>(row, "EncryptedRefreshToken"))
            .SingleOrDefaultAsync(cancellationToken);
        if (encrypted is null)
            return;

        var cleared = await disconnected.Where(row => EF.Property<string?>(row, "EncryptedRefreshToken") == encrypted)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(row => EF.Property<string?>(row, "EncryptedRefreshToken"), (string?)null)
                .SetProperty(row => EF.Property<string?>(row, "GrantedScopes"), (string?)null), cancellationToken);
        if (cleared == 1 && Unprotect(_refreshTokens, encrypted) is { } refresh)
            await oauth.RevokeAsync(refresh, cancellationToken);
    }

    private IQueryable<ExternalCalendarConnection> Connections(Guid connectionId) => db.Set<ExternalCalendarConnection>()
        .Where(row => row.Id == ExternalCalendarConnectionId.From(connectionId) && row.Provider == ExternalCalendarProvider.Google);

    private async Task EnsureAdultOwnerAsync(Guid familyId, Guid memberId, Guid userId, CancellationToken ct)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, ct) ||
            await members.FindMemberByAccountAsync(familyId, userId, ct) is not { Role: "Adult" } member ||
            member.Id != memberId)
            throw new CalendarException(CalendarErrorCode.AccessDenied, "Only the adult owner can link this calendar account.");
    }

    private void RequireCallback(string redirectUri)
    {
        if (!options.Value.AllowsCallback(redirectUri))
            throw new CalendarException(CalendarErrorCode.InvalidInput, "Google Calendar callback URI is not allowed.");
    }

    private static string StateHash(string state) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("google-calendar:" + state)));

    private static string? Unprotect(IDataProtector protector, string value)
    {
        try { return protector.Unprotect(value); }
        catch (CryptographicException) { return null; }
    }

    private static CalendarException InvalidState() =>
        new(CalendarErrorCode.InvalidInput, "Google Calendar authorization is invalid or expired.");
}
