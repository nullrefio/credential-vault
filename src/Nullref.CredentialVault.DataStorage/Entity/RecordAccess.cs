namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Who looked at a clinician's health item or its document, and when. Append-only. Written when a staff member opens the item, its history
/// or its file; a clinician looking at their own record is not a disclosure and writes nothing.
/// </summary>
public class RecordAccess : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int IpAddress = 45;
        public const int UserAgent = 300;
        public const int Action = 30;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, Indexed]
    public Guid CredentialId { get; set; }

    /// <summary>Set when a file was opened rather than the item.</summary>
    [Indexed]
    public Guid? CredentialDocumentId { get; set; }

    [Required, Indexed]
    public Guid StaffUserId { get; set; }

    /// <summary>What was done: ViewItem or DownloadDocument.</summary>
    [Required, MaxLength(MaxLengthValues.Action)]
    public string Action { get; set; } = string.Empty;

    [Required, Indexed]
    public DateTime AccessedTimestamp { get; set; } = DateTime.UtcNow;

    [MaxLength(MaxLengthValues.IpAddress)]
    public string? IpAddress { get; set; }

    [MaxLength(MaxLengthValues.UserAgent)]
    public string? UserAgent { get; set; }
}
