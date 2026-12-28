namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// The last NpiData change-feed position read, so monitoring resumes where it stopped.
/// </summary>
public class NpiFeedCursor : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public long AfterSequence { get; set; }

    public DateTime? LastRunTimestamp { get; set; }
}
