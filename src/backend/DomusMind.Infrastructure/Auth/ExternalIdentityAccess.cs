using Npgsql;
using OpenIddict.EntityFrameworkCore.Models;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore.Storage;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Auth;

public sealed class ExternalIdentityAccess(DomusMindDbContext db, ISystemInitializationState initialization,
    IRecoveryRoster? roster = null, IHouseholdReader? households = null)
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

        return await IssueAsync(userId, normalizedEmail, null, false, cancellationToken);
    }

    private async Task<AccessInvitation> IssueAsync(Guid userId, string normalizedEmail, Guid? familyId,
        bool operatorRecovery, CancellationToken cancellationToken)
    {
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
        invitation.RecoveryFamilyId = familyId;
        invitation.OperatorRecovery = operatorRecovery;
        await db.SaveChangesAsync(cancellationToken);
        return new AccessInvitation(normalizedEmail, token, invitation.ExpiresAtUtc);
    }

    public async Task<AccessInvitation> RecoverAsync(Guid familyId, Guid memberId, Guid senderId, bool operatorRecovery,
        string email, CancellationToken cancellationToken)
    {
        var normalized = NormalizeEmail(email);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var members = await roster!.LockMembersAsync(familyId, tx.GetDbTransaction(), cancellationToken);
        var target = members?.SingleOrDefault(m => m.Id == memberId);
        if (target?.AuthUserId is not { } userId || !Eligible(members!, target, operatorRecovery))
            throw Denied();
        if (!operatorRecovery && !members!.Any(m => m.AuthUserId == senderId && m.IsManager && m.Role == "Adult"))
            throw Denied();

        // Take account locks in a stable order before touching the invitation.
        var ids = new[] { userId, senderId };
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "UserId" FROM auth_users WHERE "UserId" = ANY({ids}) ORDER BY "UserId" FOR UPDATE""", cancellationToken);
        var accounts = await db.AuthUsers.AsNoTracking().Where(u => ids.Contains(u.UserId)).ToListAsync(cancellationToken);
        if (!accounts.Any(u => u.UserId == senderId && !u.IsDisabled && u.ExternalSubject != null) ||
            !accounts.Any(u => u.UserId == userId && u.ExternalSubject != null) ||
            !await db.UserFamilyAccesses.AnyAsync(g => g.FamilyId == familyId && g.UserId == userId, cancellationToken))
            throw Denied();
        if (await db.AuthUsers.AnyAsync(u => u.UserId != userId && u.Email == normalized, cancellationToken))
            throw new InvalidOperationException("This email is already assigned to an account.");
        if (await db.Set<ExternalAccessInvitation>().AnyAsync(i => i.UserId == userId && i.Email != normalized &&
            i.ExpiresAtUtc > DateTime.UtcNow, cancellationToken))
            throw new InvalidOperationException("Revoke the pending invitation before you use another email.");

        var now = DateTime.UtcNow;
        foreach (var recipient in members!.Where(m => m.Id == memberId || m.Role == "Adult"))
            db.Add(new RecoveryNotice { Id = Guid.NewGuid(), RecipientId = recipient.Id, FamilyId = familyId,
                MemberId = memberId, SentAtUtc = now });
        var link = await IssueAsync(userId, normalized, familyId, operatorRecovery, cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return link;
    }

    private static FamilyException Denied() => new(FamilyErrorCode.AccessDenied, "Recovery is not authorized.");

    private static bool Eligible(IReadOnlyList<HouseholdMember> members, HouseholdMember target, bool operatorRecovery) =>
        operatorRecovery ? target.IsManager && target.Role == "Adult" && members.Count(m => m.IsManager) == 1
            : !target.IsManager && target.Role != "Pet";

    public async Task<IReadOnlyList<RecoveryMessage>> NoticesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var messages = new List<RecoveryMessage>();
        var families = await db.UserFamilyAccesses.Where(g => g.UserId == userId).Select(g => g.FamilyId)
            .ToListAsync(cancellationToken);
        foreach (var family in families)
        {
            var members = await households!.GetMembersAsync(family, cancellationToken);
            var recipient = members?.SingleOrDefault(m => m.AuthUserId == userId);
            if (recipient is null) continue;
            var notices = await db.Set<RecoveryNotice>().AsNoTracking()
                .Where(n => n.RecipientId == recipient.Id && n.FamilyId == family &&
                    (recipient.Role == "Adult" || n.MemberId == recipient.Id)).ToListAsync(cancellationToken);
            foreach (var notice in notices)
                if (members!.SingleOrDefault(m => m.Id == notice.MemberId) is { } target)
                    messages.Add(new RecoveryMessage(notice.Id, target.DisplayName, notice.SentAtUtc, target.Id == recipient.Id));
        }
        return messages.OrderByDescending(m => m.SentAtUtc).ToArray();
    }

    public async Task<bool> DismissNoticeAsync(Guid userId, Guid noticeId, CancellationToken cancellationToken)
    {
        var notices = db.Set<RecoveryNotice>().Where(n => n.Id == noticeId &&
            db.UserFamilyAccesses.Any(g => g.UserId == userId && g.FamilyId == n.FamilyId));
        var notice = await notices.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (notice is null) return false;
        var recipient = await households!.FindMemberByAccountAsync(notice.FamilyId, userId, cancellationToken);
        if (recipient?.Id != notice.RecipientId || (recipient.Role != "Adult" && notice.MemberId != recipient.Id))
            return false;
        return await notices.ExecuteDeleteAsync(cancellationToken) == 1;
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
        var recovery = invitation.RecoveryFamilyId.HasValue;
        if (invitation.RecoveryFamilyId is { } familyId)
        {
            var members = await roster!.LockMembersAsync(familyId, transaction.GetDbTransaction(), cancellationToken);
            var target = members?.SingleOrDefault(m => m.AuthUserId == invitation.UserId);
            if (target is null || !Eligible(members!, target, invitation.OperatorRecovery)) return null;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT "UserId" FROM auth_users WHERE "UserId" = {invitation.UserId} FOR UPDATE""", cancellationToken);
            if (!await db.UserFamilyAccesses.AnyAsync(g => g.UserId == invitation.UserId && g.FamilyId == familyId, cancellationToken))
                return null;
        }
        // The atomic delete serializes redemption against replay, replacement and revocation.
        var consumed = await db.Set<ExternalAccessInvitation>().Where(x => x.UserId == invitation.UserId &&
            x.TokenHash == invitation.TokenHash && x.ExpiresAtUtc > DateTime.UtcNow).ExecuteDeleteAsync(cancellationToken);
        if (consumed != 1) return null;
        var user = await db.AuthUsers.SingleAsync(u => u.UserId == invitation.UserId, cancellationToken);
        if ((recovery ? user.ExternalSubject is null : user.IsDisabled || user.ExternalSubject is not null) ||
            await db.AuthUsers.AnyAsync(u => u.ExternalIssuer == identity.Issuer && u.ExternalSubject == identity.Subject, cancellationToken))
            return null;
        if (recovery)
        {
            user.Email = email;
            user.IsDisabled = false;
            await RevokeCredentialsAsync(user.UserId, cancellationToken);
        }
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

    private async Task RevokeCredentialsAsync(Guid userId, CancellationToken ct)
    {
        var subject = userId.ToString();
        await db.RefreshTokens.Where(t => t.UserId == userId && !t.IsRevoked)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true).SetProperty(t => t.RevokedAtUtc, DateTime.UtcNow), ct);
        await db.Set<OpenIddictEntityFrameworkCoreToken>().Where(t => t.Subject == subject)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, "revoked").SetProperty(t => t.ConcurrencyToken, Guid.NewGuid().ToString()), ct);
        await db.Set<OpenIddictEntityFrameworkCoreAuthorization>().Where(a => a.Subject == subject)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "revoked").SetProperty(a => a.ConcurrencyToken, Guid.NewGuid().ToString()), ct);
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
