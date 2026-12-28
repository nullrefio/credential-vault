namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// What a facility (or, with no facility, the agency's own library) asks of a clinician for a kind of role, such as "ICU RN".
/// A library set is copied into a facility and adjusted there; the copy is independent.
/// </summary>
public class RequirementSet : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 200;
        public const int Profession = 100;
        public const int Unit = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>Null for a set in the agency library.</summary>
    [Indexed]
    public Guid? FacilityId { get; set; }

    [Required, MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.Profession)]
    public string? Profession { get; set; }

    [MaxLength(MaxLengthValues.Unit)]
    public string? Unit { get; set; }

    [Required, Indexed]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual Facility? Facility { get; set; }
    public virtual ICollection<RequirementItem> RequirementItemList { get; set; } = [];
}
