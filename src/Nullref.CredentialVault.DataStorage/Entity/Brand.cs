namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// Lookup: which agency brand a clinician came through. Seeded by the seed service, never by a migration.
/// </summary>
public class Brand : AuditableEntityBase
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
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<Clinician> ClinicianList { get; set; } = [];
}
