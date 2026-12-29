using Npgsql;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Auth;

public sealed class ExternalIdentityAccess(DomusMindDbContext db, ISystemInitializationState initialization)
    : IExternalIdentityAccess
{
    public async Task<ExternalSession?> FindAsync(ExternalIdentity identity, CancellationToken cancellationToken)
    {
        var user = await db.AuthUsers.AsNoTracking().SingleOrDefaultAsync(
            u => u.ExternalIssuer == identity.Issuer && u.ExternalSubject == identity.Subject, cancellationToken);
        return user is null || user.IsDisabled ? null : Session(user);
    }

    public Task<bool> IsCurrentAsync(Guid userId, int version, CancellationToken cancellationToken) =>
        db.AuthUsers.AsNoTracking().AnyAsync(u => u.UserId == userId && !u.IsDisabled &&
            u.SessionVersion == version && u.ExternalSubject != null, cancellationToken);

    public async Task<AccessInvitation> InviteAsync(Guid userId, string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await db.AuthUsers.SingleAsync(u => u.UserId == userId, cancellationToken);
        if (user.IsDisabled || user.ExternalSubject is not null)
            throw new InvalidOperationException("Access is disabled or already bound to a provider identity.");
        if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
        {
            // A pending link keeps its email. Once it is revoked, the manager can correct a wrong email.
            if (await db.Set<ExternalAccessInvitation>().AnyAsync(x => x.UserId == userId && x.ExpiresAtUtc > DateTime.UtcNow, cancellationToken))
                throw new InvalidOperationException("Revoke the pending invitation before you use another email.");
            if (await db.AuthUsers.AnyAsync(u => u.Email == normalizedEmail, cancellationToken))
                throw new InvalidOperationException("This email is already assigned to an account.");
            user.Email = normalizedEmail;
        }

        var invitation = await db.Set<ExternalAccessInvitation>().FindAsync([userId], cancellationToken);
        if (invitation is null)
        {
            invitation = new ExternalAccessInvitation { UserId = userId };
            db.Add(invitation);
        }
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        invitation.Email = normalizedEmail;
        invitation.TokenHash = Hash(token);
        invitation.ExpiresAtUtc = DateTime.UtcNow.AddDays(2);
        invitation.Bootstrap = false;
        await db.SaveChangesAsync(cancellationToken);
        return new AccessInvitation(normalizedEmail, token, invitation.ExpiresAtUtc);
    }

    public async Task RevokeAsync(Guid userId, CancellationToken cancellationToken)
    {
        await db.Set<ExternalAccessInvitation>().Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        foreach (var entry in db.ChangeTracker.Entries<ExternalAccessInvitation>().Where(e => e.Entity.UserId == userId).ToArray())
            entry.State = EntityState.Detached;
    }

    public Task<ExternalSession?> AcceptAsync(ExternalIdentity identity, string token, CancellationToken cancellationToken) =>
        BindAsync(identity, string.IsNullOrWhiteSpace(token) || token.Length != 64 ? null : Hash(token), false, cancellationToken);

    public Task<ExternalSession?> ClaimAdministratorAsync(ExternalIdentity identity, CancellationToken cancellationToken) =>
        BindAsync(identity, null, true, cancellationToken);

    private async Task<ExternalSession?> BindAsync(ExternalIdentity identity, string? hash, bool bootstrap, CancellationToken cancellationToken)
    {
        if (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email) ||
            string.IsNullOrWhiteSpace(identity.Issuer) || string.IsNullOrWhiteSpace(identity.Subject) || (!bootstrap && hash is null))
            return null;

        var email = NormalizeEmail(identity.Email);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var invitation = await db.Set<ExternalAccessInvitation>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Email == email && x.Bootstrap == bootstrap && x.ExpiresAtUtc > DateTime.UtcNow &&
            (bootstrap || x.TokenHash == hash), cancellationToken);
        if (invitation is null) return null;
        // The atomic delete serializes redemption against replay, replacement and revocation.
        var consumed = await db.Set<ExternalAccessInvitation>().Where(x => x.UserId == invitation.UserId &&
            x.TokenHash == invitation.TokenHash).ExecuteDeleteAsync(cancellationToken);
        if (consumed != 1) return null;
        var user = await db.AuthUsers.SingleAsync(u => u.UserId == invitation.UserId, cancellationToken);
        if (user.IsDisabled || user.ExternalSubject is not null ||
            await db.AuthUsers.AnyAsync(u => u.ExternalIssuer == identity.Issuer && u.ExternalSubject == identity.Subject, cancellationToken))
            return null;
        user.ExternalIssuer = identity.Issuer;
        user.ExternalSubject = identity.Subject;
        user.PasswordHash = "";
        user.MustChangePassword = false;
        user.LastLoginAtUtc = DateTime.UtcNow;
        user.SessionVersion++;
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" }) { return null; }
        await transaction.CommitAsync(cancellationToken);
        return Session(user);
    }

    public async Task DesignateAdministratorAsync(string email, CancellationToken cancellationToken)
    {
        email = NormalizeEmail(email);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        if (await initialization.IsInitializedAsync(cancellationToken) || await db.AuthUsers.AnyAsync(cancellationToken))
            throw new InvalidOperationException("The installation is already initialized.");
        var user = new AuthUser { UserId = Guid.NewGuid(), Email = email, PasswordHash = "", CreatedAtUtc = DateTime.UtcNow };
        db.Add(user);
        db.Add(new ExternalAccessInvitation
        {
            UserId = user.UserId, Email = email, Bootstrap = true,
            TokenHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
        });
        await db.SaveChangesAsync(cancellationToken);
        await initialization.MarkInitializedAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static ExternalSession Session(AuthUser user) => new(user.UserId, user.Email, user.SessionVersion);
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > 256 || !System.Net.Mail.MailAddress.TryCreate(normalized, out var address) || address.Address != normalized)
            throw new ArgumentException("A valid email address is required.");
        return normalized;
    }
}
