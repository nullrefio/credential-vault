using NodaTime;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Services;

public interface IClinicianFileService
{
    /// <summary>The clinician's file as it stood at the end of a day.</summary>
    [QueryMethod]
    Task<ClinicianFileModel> Get(ClinicianFileQueryModel query);

    /// <summary>The same file as a PDF. Logged in the export log.</summary>
    [QueryMethod("Pdf")]
    Task<ExportFile> GetPdf(ClinicianFileQueryModel query);
}

/// <summary>
/// An audit view of one clinician: every credential as it stood on a date, rebuilt from the append-only <c>credential_revision</c> and
/// <c>verification</c> history, with the evidence files and hashes, the exclusion checks run, and the references. For staff who may
/// export reports (Credentialer, Executive, Admin); a Recruiter or Viewer does not see this view.
/// </summary>
[ScopedLifetime]
public class ClinicianFileService : ServiceBase, IClinicianFileService
{
    private static readonly StaffRoleConstants[] Readers = [StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Executive];

    private readonly IReportExportService _exports;

    public ClinicianFileService(IServiceConfiguration serviceConfiguration, IReportExportService exports)
        : base(serviceConfiguration)
    {
        _exports = exports.ThrowIfArgumentNull();
    }

    public async Task<ClinicianFileModel> Get(ClinicianFileQueryModel query)
    {
        query.Validate();
        await GetCallerStaff(Readers);
        return await Build(query);
    }

    public async Task<ExportFile> GetPdf(ClinicianFileQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var file = await Build(query);
        var day = file.AsOf.ToString("yyyy-MM-dd", null);

        var name = $"clinician-file-{file.ClinicianName.Replace(' ', '-')}-{day}";
        return await _exports.Produce(caller, ToDocument(file),
            new ReportRequest("clinician-file", ReportFormatConstants.Pdf, name, $"{{\"clinicianId\":\"{file.ClinicianId}\",\"asOf\":\"{day}\"}}"));
    }

    internal async Task<ClinicianFileModel> Build(ClinicianFileQueryModel query)
    {
        var asOf = _dateService.CurrentDate.Date.AddDays(-query.DaysAgo);
        var end = ClinicianFileRules.EndOfDay(asOf);

        var clinician = await _context.Clinician
            .AsNoTracking()
            .Where(x => x.Id == query.ClinicianId && x.DeletedAt == null)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.Clinician));

        var credentials = await _context.Credential.AsNoTracking().Where(x => x.ClinicianId == clinician.Id).ToListAsync();
        var revisions = await _context.CredentialRevision.AsNoTracking().Where(x => x.ClinicianId == clinician.Id).ToListAsync();
        var verifications = await _context.Verification.AsNoTracking()
            .Where(x => x.Credential.ClinicianId == clinician.Id && x.CheckedTimestamp <= end)
            .OrderBy(x => x.CheckedTimestamp).ThenBy(x => x.CreatedTimestamp)
            .ToListAsync();
        var documents = await _context.CredentialDocument.AsNoTracking()
            .Where(x => x.ClinicianId == clinician.Id && x.CreatedTimestamp <= end)
            .ToListAsync();
        var exclusions = await _context.ExclusionCheck.AsNoTracking()
            .Where(x => x.ClinicianId == clinician.Id && x.CheckedTimestamp <= end)
            .OrderBy(x => x.CheckedTimestamp)
            .ToListAsync();
        var references = await _context.ReferenceRequest.AsNoTracking()
            .Where(x => x.ClinicianId == clinician.Id && x.RequestedTimestamp <= end)
            .OrderBy(x => x.RequestedTimestamp)
            .ToListAsync();

        var people = verifications.Select(x => x.CheckedByUserId).Concat(exclusions.Select(x => x.CheckedByUserId)).OfType<Guid>().Distinct().ToList();
        var names = await _context.StaffUser.AsNoTracking().Where(x => people.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DisplayName);
        string By(Guid? id) => id is { } known && names.TryGetValue(known, out var name) ? name : "Automatic";
        var documentsById = documents.ToDictionary(x => x.Id);

        var model = new ClinicianFileModel
        {
            AsOf = asOf.ToLocalDate(),
            ClinicianId = clinician.Id,
            ClinicianName = $"{clinician.FirstName} {clinician.LastName}".Trim(),
            Npi = clinician.Npi,
            Profession = clinician.Profession,
        };

        foreach (var credential in credentials)
        {
            var details = ClinicianFileRules.Resolve(credential, revisions.Where(x => x.CredentialId == credential.Id).ToList(), end);
            if (details is null)
                continue;

            var checks = verifications.Where(x => x.CredentialId == credential.Id).ToList();
            var latest = checks.LastOrDefault();
            model.Credentials.Add(new FileCredentialModel
            {
                CredentialId = credential.Id,
                Type = details.Type,
                SubType = details.SubType,
                IssuingBody = details.IssuingBody,
                IssuingState = details.IssuingState,
                Number = details.Number,
                IssueDate = details.IssueDate?.ToLocalDate(),
                ExpiryDate = details.ExpiryDate?.ToLocalDate(),
                Status = CredentialStatusRules.Compute(latest?.Status, latest?.Source, details.ExpiryDate, asOf),
                DetailsFromHistory = details.FromHistory,
                Verifications = checks.Select(x =>
                {
                    var evidence = x.EvidenceDocumentId is { } id && documentsById.TryGetValue(id, out var file) ? file : null;
                    return new FileVerificationModel
                    {
                        Source = x.Source,
                        Status = x.Status,
                        CheckedTimestamp = x.CheckedTimestamp.ToLocalDateTime(),
                        CheckedBy = By(x.CheckedByUserId),
                        Notes = x.Notes,
                        EvidenceFileName = evidence?.FileName,
                        EvidenceSha256 = evidence?.Sha256,
                    };
                }).ToList(),
                Documents = documents.Where(x => x.CredentialId == credential.Id)
                    .Select(x => new FileDocumentModel { FileName = x.FileName, Sha256 = x.Sha256, UploadedTimestamp = x.CreatedTimestamp.ToLocalDateTime() })
                    .ToList(),
            });
        }

        model.Credentials = model.Credentials.OrderBy(x => x.Type).ThenBy(x => x.SubType).ThenBy(x => x.IssuingState).ToList();
        model.ExclusionChecks = exclusions.Select(x => new FileExclusionModel
        {
            ListName = x.ListName,
            Source = x.Source,
            Outcome = x.Outcome,
            CheckedTimestamp = x.CheckedTimestamp.ToLocalDateTime(),
            CheckedBy = By(x.CheckedByUserId),
            Detail = x.Detail,
        }).ToList();
        model.References = references.Select(x => new FileReferenceModel
        {
            RefereeName = x.RefereeName,
            RequestedTimestamp = x.RequestedTimestamp.ToLocalDateTime(),
            RespondedTimestamp = x.RespondedTimestamp is { } at && at <= end ? at.ToLocalDateTime() : null,
        }).ToList();

        return model;
    }

    private static string Text(LocalDateTime? value) => value is { } at ? at.ToString("yyyy-MM-dd HH:mm", null) : "—";

    private static string Day(LocalDate? value) => value is { } day ? day.ToString("yyyy-MM-dd", null) : "—";

    internal static ReportDocument ToDocument(ClinicianFileModel file)
    {
        var document = new ReportDocument
        {
            Title = $"Clinician file: {file.ClinicianName}",
            Subtitle = $"As it stood at the end of {Day(file.AsOf)}",
            Landscape = true,
        };

        var summary = new ReportSection { Heading = "Summary" };
        summary.Paragraphs.Add($"NPI: {file.Npi ?? "none on file"}. Profession: {file.Profession ?? "not recorded"}.");
        summary.Paragraphs.Add(
            $"{file.Credentials.Count} credentials on file that day; "
            + $"{file.Credentials.Count(x => x.Status is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring)} verified and current.");
        summary.Paragraphs.Add("Rebuilt from the append-only record of credential edits and verifications. A credential marked \"today's details\" was on file before edits were recorded, so its details are as currently held.");
        document.Sections.Add(summary);

        document.Sections.Add(new ReportSection
        {
            Heading = "Credentials",
            Table = new ReportTable
            {
                Headers = ["Type", "Sub-type", "State", "Number", "Issued", "Expires", "Status that day", "Details"],
                Rows = file.Credentials.Select(x => new List<string>
                {
                    x.Type.ToString(), x.SubType ?? "—", x.IssuingState ?? "—", x.Number ?? "—", Day(x.IssueDate), Day(x.ExpiryDate),
                    x.Status.ToString(), x.DetailsFromHistory ? "From history" : "Today's details",
                }).ToList(),
            },
        });

        var checks = file.Credentials.SelectMany(c => c.Verifications.Select(v => new List<string>
        {
            $"{c.Type}{(c.SubType is null ? string.Empty : " (" + c.SubType + ")")}", Text(v.CheckedTimestamp), v.Source.ToString(), v.Status.ToString(), v.CheckedBy,
            v.Notes ?? "—", v.EvidenceFileName is null ? "—" : $"{v.EvidenceFileName} ({v.EvidenceSha256?[..Math.Min(12, v.EvidenceSha256.Length)]}...)",
        })).ToList();
        document.Sections.Add(new ReportSection
        {
            Heading = "Verification history",
            Table = new ReportTable { Headers = ["Credential", "Checked", "Source", "Result", "By", "Notes", "Evidence"], Rows = checks },
        });

        document.Sections.Add(new ReportSection
        {
            Heading = "Exclusion screening",
            Table = new ReportTable
            {
                Headers = ["List", "Checked", "Source", "Outcome", "By", "Detail"],
                Rows = file.ExclusionChecks.Select(x => new List<string> { x.ListName, Text(x.CheckedTimestamp), x.Source.ToString(), x.Outcome.ToString(), x.CheckedBy, x.Detail ?? "—" }).ToList(),
            },
        });

        document.Sections.Add(new ReportSection
        {
            Heading = "References",
            Table = new ReportTable
            {
                Headers = ["Referee", "Requested", "Answer received"],
                Rows = file.References.Select(x => new List<string> { x.RefereeName, Text(x.RequestedTimestamp), Text(x.RespondedTimestamp) }).ToList(),
            },
        });

        return document;
    }
}
