using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Utilities;

public static class Extensions
{
    public static AlertModel ToModel(this DbEntity.Alert item)
        => new()
        {
            AlertId = item.Id,
            ClinicianId = item.ClinicianId,
            ClinicianLastName = item.Clinician.LastName,
            ClinicianFirstName = item.Clinician.FirstName,
            CredentialId = item.CredentialId,
            Type = item.Type,
            Message = item.Message,
            RaisedTimestamp = item.RaisedTimestamp.ToLocalDateTime(),
            AcknowledgedByUserId = item.AcknowledgedByUserId,
            AcknowledgedTimestamp = item.AcknowledgedTimestamp?.ToLocalDateTime(),
        };
}
