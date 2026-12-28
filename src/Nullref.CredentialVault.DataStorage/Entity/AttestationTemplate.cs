namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>A competency or policy statement a clinician reads and signs (HIPAA, bloodborne pathogens, fire safety, orientation, code of conduct). Signing puts a CompetencyAttestation credential on file.</summary>
public class AttestationTemplate : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Name = 150;
        public const int Body = 6000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    /// <summary>What the credential's sub-type says, so a requirement line can ask for it by name.</summary>
    [Required, Indexed(isUnique: true), MaxLength(MaxLengthValues.Name)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(MaxLengthValues.Body)]
    public string Body { get; set; } = string.Empty;

    [Required]
    public int Version { get; set; } = 1;

    [Required]
    public bool RequiresSignature { get; set; } = true;

    /// <summary>How long a signed attestation stays valid; null means it does not expire.</summary>
    public int? ValidityMonths { get; set; }

    [Required, Indexed]
    public bool IsActive { get; set; } = true;
}
