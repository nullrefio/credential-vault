namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Why an alert was raised. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum AlertTypeConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Expiring in 90 days")]
    [Description("A credential expires within 90 days")]
    Expiring90Days = 1,

    [Display(Name = "Expiring in 60 days")]
    [Description("A credential expires within 60 days")]
    Expiring60Days = 2,

    [Display(Name = "Expiring in 30 days")]
    [Description("A credential expires within 30 days")]
    Expiring30Days = 3,

    [Display(Name = "Expiring in 7 days")]
    [Description("A credential expires within 7 days")]
    Expiring7Days = 4,

    [Display(Name = "Expired")]
    [Description("A credential has expired")]
    Expired = 5,

    [Display(Name = "Discrepancy")]
    [Description("A source disagrees with the recorded credential")]
    Discrepancy = 6,

    [Display(Name = "Exclusion hit")]
    [Description("A clinician appears on an exclusion list")]
    ExclusionHit = 7,

    [Display(Name = "License status changed")]
    [Description("NpiData reported a license status change")]
    LicenseStatusChanged = 8,

    [Display(Name = "Medicare revoked")]
    [Description("NpiData reported a Medicare revocation")]
    MedicareRevoked = 9,

    [Display(Name = "Expires before assignment end")]
    [Description("A credential lapses before an assignment it is needed for ends")]
    ExpiresBeforeAssignmentEnd = 10,

    [Display(Name = "Assignment not ready")]
    [Description("An assignment is about to start with requirements unmet")]
    AssignmentNotReady = 11,

    [Display(Name = "Nursys discipline")]
    [Description("Nursys reported a disciplinary action on a nurse license")]
    NursysDiscipline = 12,

    [Display(Name = "Screening adverse")]
    [Description("A background check or drug screen needs staff review")]
    ScreeningAdverse = 13,

    [Display(Name = "Message failed")]
    [Description("An email or text could not be delivered")]
    MessageFailed = 14,
}
