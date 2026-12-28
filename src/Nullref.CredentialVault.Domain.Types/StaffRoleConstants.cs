namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// What a staff user may do. The service layer is the enforcement point, not the client. Stored as its underlying <c>int</c>, so the numeric values are contractual: append, never renumber or reuse.
/// </summary>
public enum StaffRoleConstants
{
    [Display(Name = "Unknown")]
    [Description("Not set")]
    Unknown = 0,

    [Display(Name = "Admin")]
    [Description("Full control, including staff seats")]
    Admin = 1,

    [Display(Name = "Credentialer")]
    [Description("Verifies credentials and builds packets")]
    Credentialer = 2,

    [Display(Name = "Recruiter")]
    [Description("Manages clinicians and requests references")]
    Recruiter = 3,

    [Display(Name = "Viewer")]
    [Description("Read-only")]
    Viewer = 4,

    [Display(Name = "Executive")]
    [Description("Reads the Insights dashboard and exports; cannot change records")]
    Executive = 5,
}
