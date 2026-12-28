namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Auth.Utilities;

/// <summary>
/// Which permissions each staff seat role holds. Code, not a table: five fixed roles in a single-tenant proof of concept
/// (D1, D2) do not earn a role-editor, and the map is reviewed in one place. It mirrors, and never loosens, the role lists
/// the services enforce themselves (the controller attribute is the first gate, the service the last).
/// </summary>
public static class RolePermissions
{
    private static readonly PermissionConstants[] Viewer =
    [
        PermissionConstants.ClinicianView,
        PermissionConstants.CredentialView,
        PermissionConstants.DocumentView,
        PermissionConstants.VerificationView,
        PermissionConstants.ExclusionView,
        PermissionConstants.AlertView,
        PermissionConstants.ReferenceView,
        PermissionConstants.PacketView,
        PermissionConstants.MessageView,
        PermissionConstants.AssignmentView,
        PermissionConstants.FacilityView,
        PermissionConstants.ChecklistView,
    ];

    private static readonly PermissionConstants[] Recruiter =
    [
        ..Viewer,
        PermissionConstants.ClinicianEdit,
        PermissionConstants.CredentialEdit,
        PermissionConstants.CredentialDelete,
        PermissionConstants.DocumentUpload,
        PermissionConstants.DocumentDelete,
        PermissionConstants.ExclusionRun,
        PermissionConstants.AlertAcknowledge,
        PermissionConstants.ReferenceRequest,
        PermissionConstants.PacketCreate,
        PermissionConstants.PacketRevoke,
        PermissionConstants.MessageSend,
        PermissionConstants.AssignmentEdit,
        PermissionConstants.ScreeningOrder,
        PermissionConstants.ChecklistAssign,
    ];

    private static readonly PermissionConstants[] Credentialer =
    [
        ..Recruiter,
        PermissionConstants.VerificationPerform,
        PermissionConstants.ReferenceVerify,
        PermissionConstants.FacilityEdit,
        PermissionConstants.ReportExport,
        PermissionConstants.HealthRecordView,
        PermissionConstants.ChecklistReview,
    ];

    /// <summary>Reads everything a Viewer reads, plus Insights and the bill rates the revenue figures rest on. Changes nothing.</summary>
    private static readonly PermissionConstants[] Executive =
    [
        ..Viewer,
        PermissionConstants.InsightsView,
        PermissionConstants.AssignmentRates,
        PermissionConstants.ReportExport,
    ];

    private static readonly PermissionConstants[] Admin = Enum.GetValues<PermissionConstants>()
        .Where(x => x != PermissionConstants.Unknown)
        .ToArray();

    public static IReadOnlyCollection<PermissionConstants> For(StaffRoleConstants role) => role switch
    {
        StaffRoleConstants.Admin => Admin,
        StaffRoleConstants.Credentialer => Credentialer,
        StaffRoleConstants.Recruiter => Recruiter,
        StaffRoleConstants.Executive => Executive,
        StaffRoleConstants.Viewer => Viewer,
        _ => [],
    };
}
