namespace Nullref.CredentialVault.Domain.Types;

/// <summary>
/// Everything a controller action can require. Adding one takes an enum value and a case in
/// <see cref="PermissionCategories.GetCategoryForPermission"/>. Stored as its underlying <c>int</c>: append, never renumber.
/// </summary>
public enum PermissionConstants
{
    Unknown = 0,

    [Display(Name = "Clinician view")]
    [Description("Clinician view")]
    ClinicianView = 1,

    [Display(Name = "Clinician edit")]
    [Description("Clinician edit")]
    ClinicianEdit = 2,

    [Display(Name = "Clinician delete")]
    [Description("Clinician delete")]
    ClinicianDelete = 3,

    [Display(Name = "Credential view")]
    [Description("Credential view")]
    CredentialView = 4,

    [Display(Name = "Credential edit")]
    [Description("Credential edit")]
    CredentialEdit = 5,

    [Display(Name = "Credential delete")]
    [Description("Credential delete")]
    CredentialDelete = 6,

    [Display(Name = "Document view")]
    [Description("Document view")]
    DocumentView = 7,

    [Display(Name = "Document upload")]
    [Description("Document upload")]
    DocumentUpload = 8,

    [Display(Name = "Document delete")]
    [Description("Document delete")]
    DocumentDelete = 9,

    [Display(Name = "Verification view")]
    [Description("Verification view")]
    VerificationView = 10,

    [Display(Name = "Verification perform")]
    [Description("Verification perform")]
    VerificationPerform = 11,

    [Display(Name = "Exclusion view")]
    [Description("Exclusion view")]
    ExclusionView = 12,

    [Display(Name = "Exclusion run")]
    [Description("Exclusion run")]
    ExclusionRun = 13,

    [Display(Name = "Alert view")]
    [Description("Alert view")]
    AlertView = 14,

    [Display(Name = "Alert acknowledge")]
    [Description("Alert acknowledge")]
    AlertAcknowledge = 15,

    [Display(Name = "Reference view")]
    [Description("Reference view")]
    ReferenceView = 16,

    [Display(Name = "Reference request")]
    [Description("Reference request")]
    ReferenceRequest = 17,

    [Display(Name = "Reference verify")]
    [Description("Reference verify")]
    ReferenceVerify = 18,

    [Display(Name = "Packet view")]
    [Description("Packet view")]
    PacketView = 19,

    [Display(Name = "Packet create")]
    [Description("Packet create")]
    PacketCreate = 20,

    [Display(Name = "Packet revoke")]
    [Description("Packet revoke")]
    PacketRevoke = 21,

    [Display(Name = "Staff view")]
    [Description("Staff view")]
    StaffView = 22,

    [Display(Name = "Staff edit")]
    [Description("Staff edit")]
    StaffEdit = 23,

    [Display(Name = "Message view")]
    [Description("Message view")]
    MessageView = 24,

    [Display(Name = "Message send")]
    [Description("Message send")]
    MessageSend = 25,

    [Display(Name = "Template edit")]
    [Description("Template edit")]
    TemplateEdit = 26,

    [Display(Name = "Assignment view")]
    [Description("Assignment view")]
    AssignmentView = 27,

    [Display(Name = "Assignment edit")]
    [Description("Assignment edit")]
    AssignmentEdit = 28,

    [Display(Name = "Facility view")]
    [Description("Facility view")]
    FacilityView = 29,

    [Display(Name = "Facility edit")]
    [Description("Facility edit")]
    FacilityEdit = 30,

    [Display(Name = "Assignment rates")]
    [Description("See and set bill rates and hours on assignments")]
    AssignmentRates = 31,

    [Display(Name = "Insights view")]
    [Description("Read the Insights dashboard")]
    InsightsView = 32,

    [Display(Name = "Report export")]
    [Description("Download audit reports and clinician files as CSV or PDF")]
    ReportExport = 33,

    [Display(Name = "Health record view")]
    [Description("See the results, dates and files of health and screening items; others see only whether an item is on file")]
    HealthRecordView = 34,

    [Display(Name = "Screening order")]
    [Description("Order a background check or drug screen for a clinician")]
    ScreeningOrder = 35,

    [Display(Name = "Checklist view")]
    [Description("See skills checklists and attestations and where each stands")]
    ChecklistView = 36,

    [Display(Name = "Checklist assign")]
    [Description("Send a skills checklist or attestation to a clinician")]
    ChecklistAssign = 37,

    [Display(Name = "Checklist review")]
    [Description("Review a submitted skills checklist and accept it onto the clinician's file")]
    ChecklistReview = 38,

    [Display(Name = "Integration view")]
    [Description("See how the outside connections (HireHub, the job board, vendor management systems) are doing")]
    IntegrationView = 39,

    [Display(Name = "Integration manage")]
    [Description("Push standing now, issue and revoke partner API keys")]
    IntegrationManage = 40,
}

/// <summary>Groups permissions for display and seeding.</summary>
public static class PermissionCategories
{
    public static string GetCategoryForPermission(PermissionConstants permission) => permission switch
    {
        PermissionConstants.Unknown => "General",
        PermissionConstants.ClinicianView => "Clinician",
        PermissionConstants.ClinicianEdit => "Clinician",
        PermissionConstants.ClinicianDelete => "Clinician",
        PermissionConstants.CredentialView => "Credential",
        PermissionConstants.CredentialEdit => "Credential",
        PermissionConstants.CredentialDelete => "Credential",
        PermissionConstants.DocumentView => "Document",
        PermissionConstants.DocumentUpload => "Document",
        PermissionConstants.DocumentDelete => "Document",
        PermissionConstants.VerificationView => "Verification",
        PermissionConstants.VerificationPerform => "Verification",
        PermissionConstants.ExclusionView => "Exclusion",
        PermissionConstants.ExclusionRun => "Exclusion",
        PermissionConstants.AlertView => "Alert",
        PermissionConstants.AlertAcknowledge => "Alert",
        PermissionConstants.ReferenceView => "Reference",
        PermissionConstants.ReferenceRequest => "Reference",
        PermissionConstants.ReferenceVerify => "Reference",
        PermissionConstants.PacketView => "Packet",
        PermissionConstants.PacketCreate => "Packet",
        PermissionConstants.PacketRevoke => "Packet",
        PermissionConstants.StaffView => "Staff",
        PermissionConstants.StaffEdit => "Staff",
        PermissionConstants.MessageView => "Message",
        PermissionConstants.MessageSend => "Message",
        PermissionConstants.TemplateEdit => "Message",
        PermissionConstants.AssignmentView => "Assignment",
        PermissionConstants.AssignmentEdit => "Assignment",
        PermissionConstants.FacilityView => "Facility",
        PermissionConstants.FacilityEdit => "Facility",
        PermissionConstants.AssignmentRates => "Assignment",
        PermissionConstants.InsightsView => "Insights",
        PermissionConstants.ReportExport => "Report",
        PermissionConstants.HealthRecordView => "Health record",
        PermissionConstants.ScreeningOrder => "Screening",
        PermissionConstants.ChecklistView => "Checklist",
        PermissionConstants.ChecklistAssign => "Checklist",
        PermissionConstants.ChecklistReview => "Checklist",
        PermissionConstants.IntegrationView => "Integration",
        PermissionConstants.IntegrationManage => "Integration",
        _ => throw new ArgumentOutOfRangeException(nameof(permission), permission, "No category defined for this permission."),
    };
}
