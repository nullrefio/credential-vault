using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Staff.Services;

public interface IStaffService
{
    [QueryMethod]
    Task<ListItemsModel<StaffUserModel>> Get();

    /// <summary>Adds a seat with no usable password and returns a setup link token, once.</summary>
    [CommandMethod]
    Task<StaffSetupLinkModel> Create(CreateStaffUserModel model);

    /// <summary>Changes name, role and active flag. Never the caller's own role or active flag.</summary>
    [CommandMethod]
    Task<StaffUserModel> Update(UpdateStaffUserModel model);

    /// <summary>Replaces any outstanding setup or reset link for a seat with a new one, returned once.</summary>
    [CommandMethod("SetupLink")]
    Task<StaffSetupLinkModel> CreateSetupLink(Guid staffUserId);
}

/// <summary>
/// Staff seats, admin only. An admin never sets or sees anyone's password: a new seat gets a random unusable hash and a
/// one-time link (the same token mechanism as a password reset, so the person chooses their own password on the existing
/// reset page). Mail is log-only in this proof of concept, so the admin hands the link over.
/// </summary>
/// <remarks>
/// The caller cannot change their own role or active flag. That one rule also guarantees the last active admin can never be
/// removed: whoever is acting is an active admin, and stays one.
/// </remarks>
[ScopedLifetime]
public class StaffService : ServiceBase, IStaffService
{
    /// <summary>A setup link outlives a forgotten-password link: the person may not open their mail for days.</summary>
    internal static readonly TimeSpan SetupLinkLifetime = TimeSpan.FromDays(7);

    private static readonly StaffRoleConstants[] AdminOnly = [StaffRoleConstants.Admin];

    public StaffService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<StaffUserModel>> Get()
    {
        var caller = await GetCallerStaff(AdminOnly);

        return await _context.StaffUser
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.DisplayName)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel(caller.Id))
            .ToListModel(_context);
    }

    public async Task<StaffSetupLinkModel> Create(CreateStaffUserModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(AdminOnly);

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _context.StaffUser.AnyAsync(x => x.Email == email))
            throw new EntityExistsException("A staff seat with that email already exists.");

        var seat = new DbEntity.StaffUser
        {
            Email = email,
            DisplayName = model.DisplayName.Trim(),
            // Unknown to everyone, including the admin: the person sets their own through the setup link.
            PasswordHash = PasswordHasher.Hash(SecureToken.Generate()),
            Role = model.Role,
            IsActive = true,
        };
        _context.StaffUser.Add(seat);

        var link = IssueLink(seat.Id);
        await _context.SaveChangesAsync();

        return new StaffSetupLinkModel { StaffUser = seat.ToModel(caller.Id), Token = link.Token, ExpiresTimestamp = link.ExpiresAt.ToLocalDateTime() };
    }

    public async Task<StaffUserModel> Update(UpdateStaffUserModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(AdminOnly);

        var seat = await _context.StaffUser
            .FirstOrDefaultAsync(x => x.Id == model.StaffUserId)
            .ThrowIfNotFoundAsync(nameof(_context.StaffUser));

        if (seat.Id == caller.Id && (model.Role != seat.Role || !model.IsActive))
            throw ValidationFailure.For(nameof(model.Role), "You cannot change your own role or deactivate your own seat. Ask another admin.");

        seat.DisplayName = model.DisplayName.Trim();
        seat.Role = model.Role;
        seat.IsActive = model.IsActive;

        // A deactivated seat cannot redeem an old link either (the reset flow refuses inactive accounts), but a spent link is tidier.
        if (!seat.IsActive)
            foreach (var token in await OutstandingTokens(seat.Id).ToListAsync())
                token.UsedTimestamp = _dateService.CurrentDate;

        await _context.SaveChangesAsync();
        return seat.ToModel(caller.Id);
    }

    public async Task<StaffSetupLinkModel> CreateSetupLink(Guid staffUserId)
    {
        var caller = await GetCallerStaff(AdminOnly);

        var seat = await _context.StaffUser
            .FirstOrDefaultAsync(x => x.Id == staffUserId)
            .ThrowIfNotFoundAsync(nameof(_context.StaffUser));

        if (!seat.IsActive)
            throw ValidationFailure.For(nameof(staffUserId), "This seat is deactivated. Reactivate it before issuing a link.");

        var now = _dateService.CurrentDate;
        foreach (var token in await OutstandingTokens(seat.Id).ToListAsync())
            token.UsedTimestamp = now;

        var link = IssueLink(seat.Id);
        await _context.SaveChangesAsync();

        return new StaffSetupLinkModel { StaffUser = seat.ToModel(caller.Id), Token = link.Token, ExpiresTimestamp = link.ExpiresAt.ToLocalDateTime() };
    }

    private IQueryable<DbEntity.PasswordResetToken> OutstandingTokens(Guid userId)
        => _context.PasswordResetToken.Where(x => x.UserId == userId && x.IsStaff && x.UsedTimestamp == null);

    private (string Token, DateTime ExpiresAt) IssueLink(Guid staffUserId)
    {
        var raw = SecureToken.Generate();
        var expiresAt = _dateService.CurrentDate.Add(SetupLinkLifetime);
        _context.PasswordResetToken.Add(new DbEntity.PasswordResetToken
        {
            UserId = staffUserId,
            IsStaff = true,
            TokenHash = SecureToken.Hash(raw),
            ExpiresTimestamp = expiresAt,
        });
        return (raw, expiresAt);
    }
}
