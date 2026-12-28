namespace Nullref.CredentialVault.DataStorage.Entity;

/// <summary>A skills checklist sent to a clinician: their answers as they save them, then the signature, then a credentialer's review.</summary>
public class ChecklistAssignment : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int ReviewNote = 1000;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required, Indexed]
    public Guid ClinicianId { get; set; }

    [Required, Indexed]
    public Guid ChecklistTemplateId { get; set; }

    [Required, Indexed, EnumConstraint(typeof(ChecklistStatusConstants))]
    public ChecklistStatusConstants Status { get; set; } = ChecklistStatusConstants.Sent;

    /// <summary>jsonb, see <see cref="ChecklistAnswers"/>.</summary>
    public ChecklistAnswers? Answers { get; set; }

    [Required]
    public Guid AssignedByUserId { get; set; }

    [Required]
    public DateTime AssignedTimestamp { get; set; }

    public DateTime? SubmittedTimestamp { get; set; }

    /// <summary>The clinician's signature on the submitted answers.</summary>
    public Guid? SignatureId { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedTimestamp { get; set; }

    [MaxLength(MaxLengthValues.ReviewNote)]
    public string? ReviewNote { get; set; }

    /// <summary>The SkillsChecklist credential a review created.</summary>
    public Guid? CredentialId { get; set; }

    public virtual Clinician Clinician { get; set; } = null!;
    public virtual ChecklistTemplate ChecklistTemplate { get; set; } = null!;
}

/// <summary>The answers given so far, keyed by item key. Stored as jsonb on <see cref="ChecklistAssignment"/>.</summary>
[ModelIgnore]
public class ChecklistAnswers
{
    public Dictionary<string, ChecklistAnswer> Items { get; set; } = [];
}

/// <summary>Proficiency 1 (no experience) to 4 (proficient), and how often the clinician does it.</summary>
[ModelIgnore]
public class ChecklistAnswer
{
    public int Rating { get; set; }

    [MaxLength(40)]
    public string? Frequency { get; set; }
}
