using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Notification.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Services;
using Nullref.CredentialVault.Integrations.Licensing.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Services;

public interface IChecklistService
{
    /// <summary>The current version of each checklist (older versions are kept for the assignments that used them).</summary>
    [QueryMethod("Templates")]
    Task<ListItemsModel<ChecklistTemplateModel>> GetTemplates();

    /// <summary>Admin: adds a checklist, or writes the next version of one. Assignments already sent keep the version they were sent.</summary>
    [CommandMethod("SaveTemplate")]
    Task<ChecklistTemplateModel> UpdateTemplate(SaveChecklistTemplateModel model);

    /// <summary>A clinician's checklists, without the answers. Staff, or the clinician themselves.</summary>
    [QueryMethod]
    Task<ListItemsModel<ChecklistAssignmentModel>> Get(Guid clinicianId);

    [QueryMethod]
    Task<ChecklistAssignmentModel> Find(Guid checklistAssignmentId);

    [CommandMethod]
    Task<ChecklistAssignmentModel> Create(AssignChecklistModel model);

    /// <summary>The clinician saves answers so far; only the clinician it was sent to.</summary>
    [CommandMethod("SaveAnswers")]
    Task<ChecklistAssignmentModel> UpdateAnswers(SaveChecklistAnswersModel model);

    /// <summary>The clinician signs and submits a complete checklist.</summary>
    [CommandMethod("Submit")]
    Task<ChecklistAssignmentModel> CreateSubmission(SubmitChecklistModel model);

    /// <summary>A credentialer accepts it (a Skills checklist goes on file, valid 12 months) or sends it back with a note.</summary>
    [CommandMethod("Review")]
    Task<ChecklistAssignmentModel> CreateReview(ReviewChecklistModel model);

    /// <summary>The checklist with its signature block, as a PDF.</summary>
    [QueryMethod("Pdf")]
    Task<ExportFile> GetPdf(Guid checklistAssignmentId);
}

[ScopedLifetime]
public class ChecklistService : ServiceBase, IChecklistService
{
    public const int ValidityMonths = 12;

    private readonly INotificationService _notifications;
    private readonly ISignatureService _signatures;
    private readonly VerificationService _verification;
    private readonly IReportExportService _exports;

    public ChecklistService(IServiceConfiguration serviceConfiguration, INotificationService notifications, ISignatureService signatures, VerificationService verification,
        IReportExportService exports) : base(serviceConfiguration)
    {
        _notifications = notifications.ThrowIfArgumentNull();
        _signatures = signatures.ThrowIfArgumentNull();
        _verification = verification.ThrowIfArgumentNull();
        _exports = exports.ThrowIfArgumentNull();
    }

    // ------------------------------------------------------------------------------- templates

    public async Task<ListItemsModel<ChecklistTemplateModel>> GetTemplates()
    {
        await GetCallerStaff();
        return await _context.ChecklistTemplate
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel())
            .ToListModel(_context);
    }

    public async Task<ChecklistTemplateModel> UpdateTemplate(SaveChecklistTemplateModel model)
    {
        model.Validate();
        await GetCallerStaff(StaffRoleConstants.Admin);

        var content = new DbEntity.ChecklistContent
        {
            Sections = model.Sections.Select(s => new DbEntity.ChecklistSection
            {
                Title = s.Title.Trim(),
                Items = s.Items.Select(i => new DbEntity.ChecklistItem { Key = i.Key.Trim(), Text = i.Text.Trim() }).ToList(),
            }).ToList(),
        };

        var version = 1;
        if (model.ChecklistTemplateId is { } id)
        {
            var previous = await _context.ChecklistTemplate.FirstOrDefaultAsync(x => x.Id == id).ThrowIfNotFoundAsync(nameof(_context.ChecklistTemplate));
            version = await _context.ChecklistTemplate.Where(x => x.Name == previous.Name).MaxAsync(x => x.Version) + 1;
            previous.IsActive = false;
        }
        else if (await _context.ChecklistTemplate.AnyAsync(x => x.IsActive && x.Name.ToLower() == model.Name.ToLower()))
            throw new EntityExistsException("A checklist with that name already exists.");

        var entity = new DbEntity.ChecklistTemplate
        {
            Name = model.Name, Profession = model.Profession, Specialty = string.IsNullOrWhiteSpace(model.Specialty) ? null : model.Specialty, Version = version, Content = content,
        };
        _context.ChecklistTemplate.Add(entity);
        await _context.SaveChangesAsync();
        return entity.ToModel();
    }

    // ------------------------------------------------------------------------------- assignments

    public async Task<ListItemsModel<ChecklistAssignmentModel>> Get(Guid clinicianId)
    {
        await EnsureStaffOrSelf(clinicianId);
        return await _context.ChecklistAssignment
            .AsNoTracking()
            .Include(x => x.ChecklistTemplate)
            .Where(x => x.ClinicianId == clinicianId)
            .OrderByDescending(x => x.AssignedTimestamp)
            .Mapper(new SearchCriteriaModel(), x => x.ToModel(detail: false))
            .ToListModel(_context);
    }

    public async Task<ChecklistAssignmentModel> Find(Guid checklistAssignmentId)
    {
        var row = await Load(checklistAssignmentId, tracked: false);
        await EnsureStaffOrSelf(row.ClinicianId);
        return row.ToModel(detail: true);
    }

    public async Task<ChecklistAssignmentModel> Create(AssignChecklistModel model)
    {
        var caller = await GetCallerStaff(StaffRoleConstants.Recruiter, StaffRoleConstants.Credentialer);
        var clinician = await _context.Clinician.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ClinicianId).ThrowIfNotFoundAsync(nameof(_context.Clinician));
        var template = await _context.ChecklistTemplate.AsNoTracking().FirstOrDefaultAsync(x => x.Id == model.ChecklistTemplateId && x.IsActive)
            .ThrowIfNotFoundAsync(nameof(_context.ChecklistTemplate));

        var open = await _context.ChecklistAssignment.AnyAsync(x => x.ClinicianId == clinician.Id && x.ChecklistTemplate.Name == template.Name
            && (x.Status == ChecklistStatusConstants.Sent || x.Status == ChecklistStatusConstants.InProgress || x.Status == ChecklistStatusConstants.Submitted));
        if (open)
            throw new EntityExistsException("That checklist is already with this clinician.");

        var entity = new DbEntity.ChecklistAssignment
        {
            ClinicianId = clinician.Id, ChecklistTemplateId = template.Id, AssignedByUserId = caller.Id, AssignedTimestamp = _dateService.CurrentDate,
        };
        _context.ChecklistAssignment.Add(entity);
        await _context.SaveChangesAsync();

        await _notifications.SendChecklistRequest(clinician.Id, entity.Id, template.Name);
        return await Find(entity.Id);
    }

    public async Task<ChecklistAssignmentModel> UpdateAnswers(SaveChecklistAnswersModel model)
    {
        model.Validate();
        var row = await Load(model.ChecklistAssignmentId, tracked: true);
        EnsureOwner(row);
        if (row.Status is not (ChecklistStatusConstants.Sent or ChecklistStatusConstants.InProgress))
            throw ValidationFailure.For(nameof(model.ChecklistAssignmentId), "This checklist can no longer be changed.");

        var keys = row.ChecklistTemplate.Content!.Sections.SelectMany(s => s.Items).Select(i => i.Key).ToHashSet();
        if (model.Answers.Any(a => !keys.Contains(a.ItemKey)))
            throw ValidationFailure.For(nameof(model.Answers), "An answer is for a skill that is not on this checklist.");

        var answers = new DbEntity.ChecklistAnswers { Items = new Dictionary<string, DbEntity.ChecklistAnswer>(row.Answers?.Items ?? []) };
        foreach (var a in model.Answers)
            answers.Items[a.ItemKey] = new DbEntity.ChecklistAnswer { Rating = a.Rating, Frequency = a.Frequency };
        row.Answers = answers;
        row.Status = ChecklistStatusConstants.InProgress;
        await _context.SaveChangesAsync();
        return row.ToModel(detail: true);
    }

    public async Task<ChecklistAssignmentModel> CreateSubmission(SubmitChecklistModel model)
    {
        model.Validate();
        var row = await Load(model.ChecklistAssignmentId, tracked: true);
        EnsureOwner(row);
        if (row.Status is not (ChecklistStatusConstants.Sent or ChecklistStatusConstants.InProgress))
            throw ValidationFailure.For(nameof(model.ChecklistAssignmentId), "This checklist has already been submitted.");

        var content = row.ChecklistTemplate.Content!;
        var answers = row.Answers ?? new DbEntity.ChecklistAnswers();
        var missing = ChecklistRules.ItemCount(content) - ChecklistRules.Answered(content, answers);
        if (missing > 0)
            throw ValidationFailure.For(nameof(model.ChecklistAssignmentId), $"Rate every skill before you sign. {missing} {(missing == 1 ? "skill is" : "skills are")} still unrated.");

        var signature = await _signatures.Record(new SignatureRequest(row.ClinicianId, "ChecklistAssignment", row.Id, row.ChecklistTemplate.Version,
            ChecklistRules.SignedContent(row.ChecklistTemplate.Name, row.ChecklistTemplate.Version, content, answers),
            $"I confirm these ratings are an honest account of my experience with each skill. I agree to sign electronically by typing my name.",
            model.TypedName, model.DrawnSignaturePng), signedByStaff: false);

        row.SignatureId = signature.Id;
        row.Status = ChecklistStatusConstants.Submitted;
        row.SubmittedTimestamp = _dateService.CurrentDate;
        row.ReviewNote = null;
        await _context.SaveChangesAsync();
        return row.ToModel(detail: true);
    }

    public async Task<ChecklistAssignmentModel> CreateReview(ReviewChecklistModel model)
    {
        model.Validate();
        var caller = await GetCallerStaff(StaffRoleConstants.Credentialer);
        var row = await Load(model.ChecklistAssignmentId, tracked: true);
        if (row.Status != ChecklistStatusConstants.Submitted)
            throw ValidationFailure.For(nameof(model.ChecklistAssignmentId), "Only a submitted checklist can be reviewed.");

        var now = _dateService.CurrentDate;
        row.ReviewedByUserId = caller.Id;
        row.ReviewedTimestamp = now;
        row.ReviewNote = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note;

        if (!model.Accepted)
        {
            // Back to the clinician. The signature row stays (append-only); they sign the revised answers afresh.
            row.Status = ChecklistStatusConstants.InProgress;
            row.SubmittedTimestamp = null;
            row.SignatureId = null;
            await _context.SaveChangesAsync();
            return row.ToModel(detail: true);
        }

        var credential = new DbEntity.Credential
        {
            ClinicianId = row.ClinicianId,
            Type = CredentialTypeConstants.SkillsChecklist,
            SubType = row.ChecklistTemplate.Name,
            IssuingBody = "Self-assessment reviewed by the agency",
            Number = $"CL-{row.Id:N}"[..11].ToUpperInvariant(),
            IssueDate = now.Date,
            ExpiryDate = now.Date.AddMonths(ValidityMonths),
        };
        _context.Credential.Add(credential);
        _context.CredentialRevision.Add(new DbEntity.CredentialRevision
        {
            CredentialId = credential.Id, ClinicianId = credential.ClinicianId, Kind = RevisionKindConstants.Created, RevisedTimestamp = now,
            Type = credential.Type, SubType = credential.SubType, IssuingBody = credential.IssuingBody, Number = credential.Number,
            IssueDate = credential.IssueDate, ExpiryDate = credential.ExpiryDate, ChangedByUserId = caller.Id, ChangedByName = caller.DisplayName,
        });
        row.CredentialId = credential.Id;
        row.Status = ChecklistStatusConstants.Reviewed;
        await _context.SaveChangesAsync();

        await _verification.Persist(credential, new LicenseCheckResult
        {
            Handled = true,
            Source = VerificationSourceConstants.ClinicianAttestation,
            Status = VerificationStatusConstants.Verified,
            Notes = $"Self-assessment signed by the clinician on {row.SubmittedTimestamp:yyyy-MM-dd} and reviewed by {caller.DisplayName}.",
            CheckedByUserId = caller.Id,
        }, raiseAlert: false);

        return row.ToModel(detail: true);
    }

    public async Task<ExportFile> GetPdf(Guid checklistAssignmentId)
    {
        var caller = await GetCallerStaff();
        var row = await Load(checklistAssignmentId, tracked: false);
        var signature = row.SignatureId is { } sid ? await _context.Signature.AsNoTracking().FirstOrDefaultAsync(x => x.Id == sid) : null;
        var clinician = await _context.Clinician.AsNoTracking().FirstAsync(x => x.Id == row.ClinicianId);
        var document = ChecklistRules.ToDocument($"{clinician.FirstName} {clinician.LastName}".Trim(), row.ChecklistTemplate.Name, row.ChecklistTemplate.Version,
            row.ChecklistTemplate.Content!, row.Answers ?? new DbEntity.ChecklistAnswers(), signature);
        var fileName = $"checklist-{clinician.LastName}-{row.ChecklistTemplate.Name}".Replace(' ', '-').Replace('/', '-');
        return await _exports.Produce(caller, document, new ReportRequest("checklist", ReportFormatConstants.Pdf, fileName, $"{{\"checklistAssignmentId\":\"{row.Id}\"}}"));
    }

    // ------------------------------------------------------------------------------- helpers

    private void EnsureOwner(DbEntity.ChecklistAssignment row)
    {
        if (!IsCallerClinician(row.ClinicianId))
            throw new ForbiddenException();
    }

    private async Task<DbEntity.ChecklistAssignment> Load(Guid id, bool tracked)
    {
        var query = tracked ? _context.ChecklistAssignment.AsQueryable() : _context.ChecklistAssignment.AsNoTracking();
        var row = await query.Include(x => x.ChecklistTemplate).FirstOrDefaultAsync(x => x.Id == id);
        if (row is null)
        {
            // A clinician learns nothing about someone else's checklist, only that there is none for them.
            throw new EntityNotFoundException(nameof(_context.ChecklistAssignment));
        }

        return row;
    }
}
