namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One unmet requirement on an assignment. Derived: rewritten whenever readiness is recomputed, so it is never edited by hand.
/// </summary>
public class AssignmentGap : AuditableEntityBase
{
    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid AssignmentId { get; set; }

    [Required]
    public Guid RequirementItemId { get; set; }

    [Required, EnumConstraint(typeof(GapKindConstants))]
    public GapKindConstants Kind { get; set; } = GapKindConstants.Unknown;

    /// <summary>The best credential found, when there is one.</summary>
    public Guid? CredentialId { get; set; }

    /// <summary>The date the credential lapses, for ExpiresBeforeEnd and Expired.</summary>
    public DateTime? LapsesOn { get; set; }

    // Navigation properties
    public virtual Assignment Assignment { get; set; }
    public virtual RequirementItem RequirementItem { get; set; }
    public virtual Credential? Credential { get; set; }
}
