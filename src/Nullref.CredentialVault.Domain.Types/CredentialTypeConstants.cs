namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What kind of item a <c>credential</c> row is. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum CredentialTypeConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "State license")]
    [Description("A state medical, nursing or allied-health license")]
    StateLicense = 1,

    [Display(Name = "Board certification")]
    [Description("A specialty board certification")]
    BoardCertification = 2,

    [Display(Name = "DEA registration")]
    [Description("A DEA controlled-substance registration")]
    DeaRegistration = 3,

    [Display(Name = "Life-support certificate")]
    [Description("BLS, ACLS, PALS or similar")]
    LifeSupportCertificate = 4,

    [Display(Name = "Exclusion status")]
    [Description("Federal and state exclusion-list standing")]
    ExclusionStatus = 5,

    [Display(Name = "Reference")]
    [Description("A professional reference")]
    Reference = 6,

    [Display(Name = "Supporting document")]
    [Description("Any other supporting document")]
    SupportingDocument = 7,

    [Display(Name = "Immunization")]
    [Description("A vaccine or titer record, for example MMR, Hep B or influenza")]
    Immunization = 8,

    [Display(Name = "TB test")]
    [Description("A tuberculosis skin test or blood test (IGRA)")]
    TbTest = 9,

    [Display(Name = "Drug screen")]
    [Description("A drug screen result")]
    DrugScreen = 10,

    [Display(Name = "Background check")]
    [Description("A background check result")]
    BackgroundCheck = 11,

    [Display(Name = "Fit test")]
    [Description("An N95 or respirator fit test")]
    FitTest = 12,

    [Display(Name = "Physical exam")]
    [Description("A pre-placement physical")]
    PhysicalExam = 13,

    [Display(Name = "Skills checklist")]
    [Description("A completed skills checklist")]
    SkillsChecklist = 14,

    [Display(Name = "Competency attestation")]
    [Description("A signed competency or policy attestation")]
    CompetencyAttestation = 15,

    [Display(Name = "Continuing education")]
    [Description("Continuing education credits")]
    ContinuingEducation = 16,
}
