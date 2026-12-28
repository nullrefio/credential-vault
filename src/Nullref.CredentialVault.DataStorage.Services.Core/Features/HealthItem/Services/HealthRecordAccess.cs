using Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;

public interface IHealthRecordAccess
{
    /// <summary>Whether the caller may see results, dates and files of this clinician's health items: the clinician, or a seat that holds HealthRecordView.</summary>
    Task<bool> CanSeeResults(Guid clinicianId);

    /// <summary>Writes the access row for a staff member who opened a health item or its file. A clinician opening their own record writes nothing.</summary>
    Task Log(Guid clinicianId, Guid credentialId, string action, Guid? documentId = null);
}

/// <summary>Who may see a health record, and the log of who did (plan 1b). Not exposed as an endpoint: the services that return health data call it.</summary>
[ScopedLifetime]
public class HealthRecordAccess : ServiceBase, IHealthRecordAccess
{
    public const string ViewItem = "ViewItem";
    public const string DownloadDocument = "DownloadDocument";

    public HealthRecordAccess(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<bool> CanSeeResults(Guid clinicianId)
    {
        if (IsCallerClinician(clinicianId)) return true;

        var seat = await _context.StaffUser.AsNoTracking().FirstOrDefaultAsync(x => x.Id == _userContextService.UserId);
        return seat is { IsActive: true } && RolePermissions.For(seat.Role).Contains(PermissionConstants.HealthRecordView);
    }

    public async Task Log(Guid clinicianId, Guid credentialId, string action, Guid? documentId = null)
    {
        if (IsCallerClinician(clinicianId)) return;

        var origin = _serviceConfiguration.Origin;
        _context.RecordAccess.Add(new DbEntity.RecordAccess
        {
            ClinicianId = clinicianId,
            CredentialId = credentialId,
            CredentialDocumentId = documentId,
            StaffUserId = _userContextService.UserId,
            Action = action,
            AccessedTimestamp = _dateService.CurrentDate,
            IpAddress = origin.IpAddress,
            UserAgent = origin.UserAgent,
        });
        await _context.SaveChangesAsync();
    }
}
