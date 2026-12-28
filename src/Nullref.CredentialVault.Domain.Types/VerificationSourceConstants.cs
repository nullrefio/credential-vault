namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Where a verification came from. Paid sources are listed so they can be added without a schema change. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum VerificationSourceConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Manual")]
    [Description("A credentialer checked the issuer and recorded evidence")]
    Manual = 1,

    [Display(Name = "NpiData state board")]
    [Description("State-board license data served by NpiData")]
    NpiDataStateBoard = 2,

    [Display(Name = "NpiData exclusion")]
    [Description("OIG LEIE, SAM.gov and state Medicaid lists served by NpiData")]
    NpiDataExclusion = 3,

    [Display(Name = "NpiData NPPES")]
    [Description("NPPES identity served by NpiData")]
    NpiDataNppes = 4,

    [Display(Name = "Nursys")]
    [Description("NCSBN Nursys QuickConfirm and e-Notify")]
    Nursys = 5,

    [Display(Name = "NPDB")]
    [Description("National Practitioner Data Bank (out of scope for the proof of concept)")]
    Npdb = 6,

    [Display(Name = "FSMB")]
    [Description("Federation of State Medical Boards (out of scope)")]
    Fsmb = 7,

    [Display(Name = "ABMS")]
    [Description("American Board of Medical Specialties (out of scope)")]
    Abms = 8,

    [Display(Name = "DEA via NTIS")]
    [Description("DEA registration look-up (out of scope)")]
    DeaNtis = 9,

    [Display(Name = "Screening vendor")]
    [Description("A background check or drug screen vendor reported the outcome")]
    ScreeningVendor = 10,

    [Display(Name = "Clinician attestation")]
    [Description("The clinician attested and signed, and staff reviewed it")]
    ClinicianAttestation = 11,

    [Display(Name = "Document extraction")]
    [Description("Values were read from an uploaded document; recorded as how the data was entered, never as a verification")]
    DocumentExtraction = 12,
}
