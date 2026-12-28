using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Alert.Models;

[ReadOnly(true)]
public class AlertModel : AbstractValidatableModel, IModel
{
    [Required]
    [Sortable(AppendLast = true, MappedField = nameof(DbEntity.Alert.Id))]
    public Guid AlertId { get; internal set; }

    [Required]
    public Guid ClinicianId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.LastName)]
    public string ClinicianLastName { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Clinician.MaxLengthValues.FirstName)]
    public string ClinicianFirstName { get; internal set; }

    public Guid? CredentialId { get; internal set; }

    [Required]
    [EnumDataType(typeof(AlertTypeConstants))]
    [Sortable(MappedField = nameof(DbEntity.Alert.Type))]
    public AlertTypeConstants Type { get; internal set; }

    [Required]
    [MaxLength(DbEntity.Alert.MaxLengthValues.Message)]
    public string Message { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    [Sortable(MappedField = nameof(DbEntity.Alert.RaisedTimestamp))]
    public LocalDateTime RaisedTimestamp { get; internal set; }

    public Guid? AcknowledgedByUserId { get; internal set; }
    [LocalDateTimeRange]
    public LocalDateTime? AcknowledgedTimestamp { get; internal set; }
}
