namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// A kind of health or screening item an agency tracks (MMR, TB (IGRA), 10-panel, N95 fit test) with how long it stays valid and whether it can be
/// declined. User-editable data, so a table and not an enum (standards section 3). Seeded; an Admin edits it. The credential editor offers these as sub-types.
/// </summary>
public class HealthItemType : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int SubType = 50;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed, EnumConstraint(typeof(CredentialTypeConstants))]
    public CredentialTypeConstants CredentialType { get; set; } = CredentialTypeConstants.Unknown;

    /// <summary>The sub-type name as written on a credential, for example MMR or TB (IGRA).</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.SubType)]
    public string SubType { get; set; } = string.Empty;

    [Required, EnumConstraint(typeof(HealthValidityKindConstants))]
    public HealthValidityKindConstants ValidityKind { get; set; } = HealthValidityKindConstants.Unknown;

    /// <summary>The number of months or days, depending on <see cref="ValidityKind"/>.</summary>
    public int? ValidityAmount { get; set; }

    /// <summary>For a season: the month (1 to 12) and day the item stops being valid, in the year of the result or the next one.</summary>
    public int? SeasonEndMonth { get; set; }

    public int? SeasonEndDay { get; set; }

    /// <summary>Whether a clinician may decline the item with an exemption (influenza, COVID-19).</summary>
    [Required]
    public bool AllowsDeclination { get; set; }

    [Required]
    public bool IsActive { get; set; } = true;

    [Required]
    public int SortOrder { get; set; }
}
