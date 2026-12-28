namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>
/// One call to an outside system and how it went: the log behind the integrations page. Append-only. Holds the standing word and
/// the outcome, never anything the other system sent back beyond a short message.
/// </summary>
public class IntegrationEvent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Service = 30;
        public const int Kind = 30;
        public const int Detail = 30;
        public const int Message = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>The system: <c>HireHub</c>, <c>JobBoard</c> or <c>Vms</c>.</summary>
    [Required, Indexed, MaxLength(MaxLengthValues.Service)]
    public string Service { get; set; } = string.Empty;

    /// <summary>What was done: <c>StandingPush</c>, <c>BadgeRead</c> or <c>VmsSubmit</c>.</summary>
    [Required, MaxLength(MaxLengthValues.Kind)]
    public string Kind { get; set; } = string.Empty;

    [Indexed]
    public Guid? ClinicianId { get; set; }

    [Required, EnumConstraint(typeof(IntegrationOutcomeConstants))]
    public IntegrationOutcomeConstants Outcome { get; set; } = IntegrationOutcomeConstants.Succeeded;

    /// <summary>The standing word that was sent (Verified, Expiring, ...), when there is one.</summary>
    [MaxLength(MaxLengthValues.Detail)]
    public string? Detail { get; set; }

    [MaxLength(MaxLengthValues.Message)]
    public string? Message { get; set; }

    [Required, Indexed]
    public DateTime OccurredTimestamp { get; set; }
}
