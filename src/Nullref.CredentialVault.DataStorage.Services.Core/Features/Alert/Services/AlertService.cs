using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Services;

public interface IAlertService
{
    [QueryMethod]
    Task<PaginatedResponseModel<AlertModel>> Get(AlertQueryModel query);

    /// <summary>Marks an alert seen. Idempotent: acknowledging twice keeps the first person and time.</summary>
    [CommandMethod]
    Task<AlertModel> Acknowledge(Guid alertId);
}

/// <summary>
/// Alerts are raised by the monitoring sweeps and by checks (<see cref="Raise"/>), never by a caller. Staff of any role
/// read and acknowledge them.
/// </summary>
[ScopedLifetime]
public class AlertService : ServiceBase, IAlertService
{
    private readonly INotificationService _notifications;

    public AlertService(IServiceConfiguration serviceConfiguration, INotificationService notifications)
        : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
    }

    public async Task<PaginatedResponseModel<AlertModel>> Get(AlertQueryModel query)
    {
        query.Validate();
        await GetCallerStaff();

        var types = query.TypeFilter is { Count: > 0 } ? query.TypeFilter : null;

        var lambda = _context.Alert
            .AsNoTracking()
            .Include(x => x.Clinician)
            .Where(x => query.IncludeAcknowledged || x.AcknowledgedTimestamp == null)
            .Where(x => query.ClinicianId == null || x.ClinicianId == query.ClinicianId)
            .Where(x => types == null || types.Contains(x.Type))
            .WhereContainsCi(query.Search?.Trim(), x => x.Message, x => x.Clinician.LastName, x => x.Clinician.FirstName);
        var cacher = lambda.GetQueryCountCache(_serviceConfiguration);

        if (string.IsNullOrWhiteSpace(query.Order))
            query.Order = nameof(AlertModel.RaisedTimestamp) + ",desc"; // newest first; "field,direction" is the form the reference website sends (unverified here, see AGENTS.md)

        return await lambda
            .Mapper(query, x => x.ToModel())
            .ApplySort()
            .ToPagedModel(cacher);
    }

    public async Task<AlertModel> Acknowledge(Guid alertId)
    {
        var caller = await GetCallerStaff(StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Recruiter);

        var alert = await _context.Alert
            .Include(x => x.Clinician)
            .FirstOrDefaultAsync(x => x.Id == alertId)
            .ThrowIfNotFoundAsync(nameof(_context.Alert));

        if (alert.AcknowledgedTimestamp is null)
        {
            alert.AcknowledgedByUserId = caller.Id;
            alert.AcknowledgedTimestamp = _dateService.CurrentDate;
            await _context.SaveChangesAsync();
        }

        return alert.ToModel();
    }

    /// <summary>
    /// Raises an alert unless one with the same <paramref name="dedupeKey"/> already exists (acknowledged or not), so a
    /// sweep that runs again never repeats itself. Returns true when a new alert was written. Not a caller-facing
    /// method: no authorisation, because the monitoring job and the checks hold their own.
    /// </summary>
    public async Task<bool> Raise(Guid clinicianId, Guid? credentialId, AlertTypeConstants type, string message, string dedupeKey)
    {
        dedupeKey = Truncate(dedupeKey, DbEntity.Alert.MaxLengthValues.DedupeKey);
        if (await _context.Alert.AnyAsync(x => x.DedupeKey == dedupeKey))
            return false;

        _context.Alert.Add(new DbEntity.Alert
        {
            ClinicianId = clinicianId,
            CredentialId = credentialId,
            Type = type,
            Message = Truncate(message, DbEntity.Alert.MaxLengthValues.Message),
            DedupeKey = dedupeKey,
            RaisedTimestamp = _dateService.CurrentDate,
        });
        await _context.SaveChangesAsync();

        try
        {
            await _notifications.SendAlert(type, message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Alert {Type} was saved but the notification failed", type);
        }

        return true;
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
