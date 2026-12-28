namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>One line of a requirement set: a kind of credential, and how strictly it must be met.</summary>
public class RequirementItem : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int SubType = 50;
        public const int Notes = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid RequirementSetId { get; set; }

    [Required, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; } = CredentialTypeConstants.Unknown;

    /// <summary>For example ACLS, MMR or TB (IGRA). Empty means any credential of the type.</summary>
    [MaxLength(MaxLengthValues.SubType)]
    public string? SubType { get; set; }

    /// <summary>When false, a credential that is on file but not yet checked still meets the requirement.</summary>
    [Required]
    public bool MustBeVerified { get; set; } = true;

    [Required]
    public bool MustBeValidThroughAssignmentEnd { get; set; } = true;

    /// <summary>A multistate nurse license from a compact member state meets a state-license requirement in another member state.</summary>
    [Required]
    public bool AcceptsCompactLicense { get; set; }

    /// <summary>A health item the clinician declined with an exemption (flu, COVID-19) meets this line. Off, a declination is a gap.</summary>
    [Required]
    public bool AcceptsDeclination { get; set; }

    /// <summary>An optional item is shown on the checklist but never makes an assignment less ready.</summary>
    [Required]
    public bool IsOptional { get; set; }

    [MaxLength(MaxLengthValues.Notes)]
    public string? Notes { get; set; }

    [Required]
    public int SortOrder { get; set; }

    // Navigation properties
    public virtual RequirementSet RequirementSet { get; set; }
}
