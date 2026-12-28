using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Services;

public interface IPasswordService
{
    [CommandMethod]
    Task RequestReset(ForgotPasswordModel model);

    [CommandMethod]
    Task Reset(ResetPasswordModel model);
}

/// <summary>Resetting a forgotten password for a staff seat or a clinician login.</summary>
/// <remarks>
/// Nothing here reveals whether an account exists. <see cref="RequestReset"/> answers a known and an
/// unknown address identically, and <see cref="Reset"/> gives one failure for a token that is unknown,
/// expired, spent, or issued to a different address. Only the hash of the token is stored.
/// </remarks>
[ScopedLifetime]
public class PasswordService : ServiceBase, IPasswordService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    /// <summary>Asking twice inside this window leaves the outstanding token standing.</summary>
    private static readonly TimeSpan ReissueWindow = TimeSpan.FromMinutes(1);

    private readonly INotificationService _notifications;

    public PasswordService(IServiceConfiguration serviceConfiguration, INotificationService notifications)
        : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task RequestReset(ForgotPasswordModel model)
    {
        model.Validate();

        var email = model.Email.Trim().ToLowerInvariant();
        var now = _dateService.CurrentDate;
        var pending = new List<(Account Account, string RawToken, DateTime ExpiresAt)>();

        foreach (var account in await FindAccountsByEmail(email))
        {
            if (!account.IsActive) continue;

            var outstanding = await OutstandingTokens(account.Id)
                .OrderByDescending(x => x.CreatedTimestamp)
                .FirstOrDefaultAsync();

            if (outstanding is not null && now - outstanding.CreatedTimestamp < ReissueWindow)
                continue;

            foreach (var token in await OutstandingTokens(account.Id).ToListAsync())
                token.UsedTimestamp = now;

            var rawToken = SecureToken.Generate();
            var expiresAt = now.Add(TokenLifetime);

            _context.PasswordResetToken.Add(new DbEntity.PasswordResetToken
            {
                UserId = account.Id,
                IsStaff = account.IsStaff,
                TokenHash = SecureToken.Hash(rawToken),
                ExpiresTimestamp = expiresAt,
            });

            pending.Add((account, rawToken, expiresAt));
        }

        if (pending.Count == 0)
        {
            _logger.LogInformation("Password reset requested for an address with no active account. Responding as though it succeeded.");
            return;
        }

        await _context.SaveChangesAsync();

        foreach (var (account, rawToken, expiresAt) in pending)
            await _notifications.SendPasswordReset(account.Email, account.DisplayName, rawToken, expiresAt);
    }

    public async Task Reset(ResetPasswordModel model)
    {
        model.Validate();

        var tokenHash = SecureToken.Hash(model.Token);
        var now = _dateService.CurrentDate;

        var entity = await _context.PasswordResetToken.FirstOrDefaultAsync(x => x.TokenHash == tokenHash);
        if (entity is null || entity.UsedTimestamp is not null || entity.ExpiresTimestamp <= now)
            throw new UnauthorizedException();

        var account = await FindAccountByToken(entity);
        var email = model.Email.Trim().ToLowerInvariant();

        // The address on the form must be the address the token was issued to; otherwise a leaked
        // token is a bare capability.
        if (account is null || !account.IsActive
            || !string.Equals(account.Email.Trim(), email, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedException();

        account.SetPasswordHash(PasswordHasher.Hash(model.NewPassword));
        entity.UsedTimestamp = now;

        foreach (var sibling in await OutstandingTokens(account.Id).ToListAsync())
            sibling.UsedTimestamp = now;

        await _context.SaveChangesAsync();
        _logger.LogInformation("{Kind} {AccountId} redeemed a password reset token.", account.IsStaff ? "Staff" : "Clinician", account.Id);
    }

    private IQueryable<DbEntity.PasswordResetToken> OutstandingTokens(Guid userId)
        => _context.PasswordResetToken.Where(x => x.UserId == userId && x.UsedTimestamp == null);

    private async Task<List<Account>> FindAccountsByEmail(string email)
    {
        var accounts = new List<Account>();

        var staff = await _context.StaffUser.FirstOrDefaultAsync(x => x.Email == email);
        if (staff is not null) accounts.Add(Wrap(staff));

        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Email == email);
        if (clinician is not null) accounts.Add(Wrap(clinician));

        return accounts;
    }

    private async Task<Account?> FindAccountByToken(DbEntity.PasswordResetToken entity)
    {
        if (entity.IsStaff)
        {
            var staff = await _context.StaffUser.FirstOrDefaultAsync(x => x.Id == entity.UserId);
            return staff is null ? null : Wrap(staff);
        }

        var clinician = await _context.Clinician.FirstOrDefaultAsync(x => x.Id == entity.UserId);
        return clinician is null ? null : Wrap(clinician);
    }

    private static Account Wrap(DbEntity.StaffUser e)
        => new(true, e.Id, e.Email, e.DisplayName, e.IsActive, hash => e.PasswordHash = hash);

    private static Account Wrap(DbEntity.Clinician e)
        => new(false, e.Id, e.Email, $"{e.FirstName} {e.LastName}".Trim(), e.IsActive && e.DeletedAt is null, hash => e.PasswordHash = hash);

    /// <summary>
    /// A view over whichever tracked account entity is in play. The two entities share no base type
    /// exposing <c>PasswordHash</c>, and giving them one would put an authentication concern into the entity model.
    /// </summary>
    private sealed record Account(bool IsStaff, Guid Id, string Email, string DisplayName, bool IsActive, Action<string> SetPasswordHash);
}
