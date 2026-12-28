namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A state or territory's place in a licensure compact (the Nurse Licensure Compact today). A lookup table, not an enum (standards
/// section 3): membership changes by law, so an Admin can correct it without a deploy. <see cref="VerifiedOn"/> says when someone last
/// checked it against the compact's own list.
/// </summary>
public class CompactJurisdiction : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int StateCode = 2;
        public const int Compact = 20;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed, MaxLength(MaxLengthValues.StateCode)]
    public string StateCode { get; set; } = string.Empty;

    /// <summary>Which compact, for example NLC (nurses).</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.Compact)]
    public string Compact { get; set; } = "NLC";

    [Required]
    public bool IsMember { get; set; }

    [Required, EnumConstraint(typeof(CompactImplementationConstants))]
    public CompactImplementationConstants ImplementationStatus { get; set; } = CompactImplementationConstants.Unknown;

    public DateTime? EffectiveDate { get; set; }

    [Required]
    public DateTime VerifiedOn { get; set; }
}
