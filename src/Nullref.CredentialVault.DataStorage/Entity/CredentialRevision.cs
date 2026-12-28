namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// What a credential said after each add, edit or removal: its type, sub-type, issuer, state, number and dates, with who changed it
/// and when. Append-only. Without it the "clinician file as of a date" export could only show today's values. Written in the same
/// <c>SaveChanges</c> as the change itself.
/// </summary>
public class CredentialRevision : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ChangedByName = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid CredentialId { get; set; }

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(RevisionKindConstants))]
    public RevisionKindConstants Kind { get; set; } = RevisionKindConstants.Unknown;

    /// <summary>When the change happened (UTC). A column of its own, not the row's audit time, so a backfill can carry the true date.</summary>
    [Required, Indexed]
    public DateTime RevisedTimestamp { get; set; } = DateTime.UtcNow;

    // The credential's values after the change.
    [Required, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants Type { get; set; } = CredentialTypeConstants.Unknown;

    [MaxLength(Credential.MaxLengthValues.SubType)]
    public string? SubType { get; set; }

    [MaxLength(Credential.MaxLengthValues.IssuingBody)]
    public string? IssuingBody { get; set; }

    [MaxLength(Credential.MaxLengthValues.IssuingState)]
    public string? IssuingState { get; set; }

    [MaxLength(Credential.MaxLengthValues.Number)]
    public string? Number { get; set; }

    public DateTime? IssueDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    /// <summary>The staff seat or clinician who made the change. No foreign key: it may be either, and the row must outlive both.</summary>
    public Guid? ChangedByUserId { get; set; }

    /// <summary>Their name when they did it, so a renamed or removed seat does not rewrite history.</summary>
    [MaxLength(MaxLengthValues.ChangedByName)]
    public string? ChangedByName { get; set; }

    public virtual Credential Credential { get; set; } = null!;
}
