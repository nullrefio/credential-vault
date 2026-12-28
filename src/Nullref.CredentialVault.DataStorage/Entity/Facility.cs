namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A hospital, clinic or other site clinicians are placed at. It is never deleted, only made inactive: assignments cite it.
/// </summary>
public class Facility : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 200;
        public const int City = 100;
        public const int State = 2;
        public const int VmsFacilityCode = 100;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed, MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.City)]
    public string? City { get; set; }

    /// <summary>Two-letter state. A state-license requirement is met by a license from this state.</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.State)]
    public string State { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(VmsKindConstants))]
    public VmsKindConstants VmsKind { get; set; } = VmsKindConstants.None;

    [MaxLength(MaxLengthValues.VmsFacilityCode)]
    public string? VmsFacilityCode { get; set; }

    [Required, Indexed]
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<RequirementSet> RequirementSetList { get; set; } = [];
}
