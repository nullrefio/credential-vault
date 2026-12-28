using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Export.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Models;
using Nullref.CredentialVault.Infrastructure.Reports;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Features.Report.Services;

public interface IReportService
{
    /// <summary>Every clinician's credentials as of a day: status, expiry, last verified and the source.</summary>
    [QueryMethod("Compliance")]
    Task<ExportFile> GetCompliance(ComplianceReportQueryModel query);

    /// <summary>Credentials expiring within a number of days, and those already lapsed.</summary>
    [QueryMethod("Expirations")]
    Task<ExportFile> GetExpirations(ExpirationReportQueryModel query);

    /// <summary>Every exclusion check run in the window: the list, the outcome and who ran it.</summary>
    [QueryMethod("ExclusionScreening")]
    Task<ExportFile> GetExclusionScreening(WindowReportQueryModel query);

    /// <summary>Who verified what, and what the automatic checks found, in the window.</summary>
    [QueryMethod("VerificationActivity")]
    Task<ExportFile> GetVerificationActivity(WindowReportQueryModel query);

    /// <summary>Every view and download of a shared packet in the window.</summary>
    [QueryMethod("PacketAccess")]
    Task<ExportFile> GetPacketAccess(WindowReportQueryModel query);
}

/// <summary>
/// The audit reports (Part E4): the evidence an auditor asks for, as a CSV or a PDF. Each is one table so the CSV is the same
/// rows the PDF shows. Every download is written to the export log by <see cref="ReportExportService.Produce"/>. The wording
/// says what was recorded; nothing is described as certified or approved.
/// </summary>
[ScopedLifetime]
public class ReportService : ServiceBase, IReportService
{
    private static readonly StaffRoleConstants[] Readers = [StaffRoleConstants.Admin, StaffRoleConstants.Credentialer, StaffRoleConstants.Executive];

    private readonly IReportExportService _exports;

    public ReportService(IServiceConfiguration serviceConfiguration, IReportExportService exports) : base(serviceConfiguration)
    {
        _exports = exports.ThrowIfArgumentNull();
    }

    private static string Day(DateTime? value) => value is { } at ? at.ToString("yyyy-MM-dd", null) : "—";

    private static string Stamp(DateTime value) => value.ToString("yyyy-MM-dd HH:mm", null);

    private static string Name(DbEntity.Clinician x) => $"{x.FirstName} {x.LastName}".Trim();

    private static string TypeText(CredentialTypeConstants type, string? subType) => string.IsNullOrWhiteSpace(subType) ? type.ToString() : $"{type} ({subType})";

    private Task<ExportFile> Emit(DbEntity.StaffUser caller, ReportFormatConstants format, string key, string title, string subtitle, string summary, List<string> headers, List<List<string>> rows, string parameters)
    {
        var document = new ReportDocument { Title = title, Subtitle = subtitle, Landscape = true };
        document.Sections.Add(new ReportSection
        {
            Heading = "Report",
            Paragraphs = [summary, $"{rows.Count} rows."],
            Table = new ReportTable { Headers = headers, Rows = rows },
        });
        var stamp = _dateService.CurrentDate.ToString("yyyy-MM-dd", null);
        return _exports.Produce(caller, document, new ReportRequest(key, format, $"{key}-{stamp}", parameters));
    }

    public async Task<ExportFile> GetCompliance(ComplianceReportQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var asOf = _dateService.CurrentDate.Date.AddDays(-query.DaysAgo);
        var end = ClinicianFileRules.EndOfDay(asOf);

        var clinicians = _context.Clinician.AsNoTracking().Where(x => x.DeletedAt == null);
        if (query.BrandId is { } brand)
            clinicians = clinicians.Where(x => x.BrandId == brand);
        if (query.FacilityId is { } facility)
        {
            var placed = _context.Assignment.Where(x => x.FacilityId == facility && x.Status != AssignmentStatusConstants.Cancelled && x.Status != AssignmentStatusConstants.Completed).Select(x => x.ClinicianId);
            clinicians = clinicians.Where(x => placed.Contains(x.Id));
        }

        var people = await clinicians.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync();
        var ids = people.Select(x => x.Id).ToList();
        var credentials = await _context.Credential.AsNoTracking().Where(x => ids.Contains(x.ClinicianId)).ToListAsync();
        var credentialIds = credentials.Select(x => x.Id).ToList();
        var revisions = (await _context.CredentialRevision.AsNoTracking().Where(x => ids.Contains(x.ClinicianId)).ToListAsync()).ToLookup(x => x.CredentialId);
        var checks = (await _context.Verification.AsNoTracking()
                .Where(x => credentialIds.Contains(x.CredentialId) && x.CheckedTimestamp <= end)
                .OrderBy(x => x.CheckedTimestamp).ThenBy(x => x.CreatedTimestamp)
                .ToListAsync())
            .ToLookup(x => x.CredentialId);

        var rows = new List<List<string>>();
        foreach (var person in people)
        {
            foreach (var credential in credentials.Where(x => x.ClinicianId == person.Id))
            {
                var details = ClinicianFileRules.Resolve(credential, revisions[credential.Id].ToList(), end);
                if (details is null)
                    continue;

                var history = checks[credential.Id].ToList();
                var latest = history.LastOrDefault();
                var verified = history.LastOrDefault(x => x.Status == VerificationStatusConstants.Verified);
                var status = CredentialStatusRules.Compute(latest?.Status, latest?.Source, details.ExpiryDate, asOf);
                rows.Add([
                    Name(person), person.Npi ?? "—", TypeText(details.Type, details.SubType), details.IssuingState ?? "—", details.Number ?? "—",
                    Day(details.ExpiryDate), status.ToString(), Day(verified?.CheckedTimestamp), verified?.Source.ToString() ?? "—",
                ]);
            }
        }

        var day = asOf.ToString("yyyy-MM-dd", null);
        return await Emit(caller, query.Format, "compliance", "Credential compliance", $"As it stood at the end of {day}",
            "One row per credential on file that day, with the status the rules gave it, the last successful check and the source it was checked against.",
            ["Clinician", "NPI", "Credential", "State", "Number", "Expires", "Status", "Last verified", "Source"], rows,
            $"{{\"asOf\":\"{day}\",\"brandId\":\"{query.BrandId}\",\"facilityId\":\"{query.FacilityId}\"}}");
    }

    public async Task<ExportFile> GetExpirations(ExpirationReportQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var today = _dateService.CurrentDate.Date;
        var until = today.AddDays(query.Days + 1);

        var found = await _context.Credential.AsNoTracking()
            .Where(x => x.DeletedAt == null && x.Clinician.DeletedAt == null && x.ExpiryDate != null && x.ExpiryDate < until)
            .OrderBy(x => x.ExpiryDate)
            .Select(x => new { x.Clinician.FirstName, x.Clinician.LastName, x.Type, x.SubType, x.IssuingState, x.Number, x.ExpiryDate, x.Status })
            .ToListAsync();

        var rows = found.Select(x =>
        {
            var left = (int)(x.ExpiryDate!.Value.Date - today).TotalDays;
            return new List<string>
            {
                $"{x.FirstName} {x.LastName}".Trim(), TypeText(x.Type, x.SubType), x.IssuingState ?? "—", x.Number ?? "—", Day(x.ExpiryDate),
                left < 0 ? $"Lapsed {-left} days ago" : left == 0 ? "Today" : $"{left} days", x.Status.ToString(),
            };
        }).ToList();

        return await Emit(caller, query.Format, "expirations", "Credential expirations", $"Lapsed, or lapsing within {query.Days} days of {today:yyyy-MM-dd}",
            "Soonest first. Credentials that have already lapsed are included so nothing is dropped from the list.",
            ["Clinician", "Credential", "State", "Number", "Expires", "Time left", "Status"], rows, $"{{\"days\":{query.Days}}}");
    }

    public async Task<ExportFile> GetExclusionScreening(WindowReportQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var since = _dateService.CurrentDate.AddDays(-query.Days);

        var checks = await _context.ExclusionCheck.AsNoTracking().Where(x => x.CheckedTimestamp >= since).OrderByDescending(x => x.CheckedTimestamp).ToListAsync();
        var clinicians = await NamesOf(checks.Select(x => x.ClinicianId));
        var staff = await StaffNamesOf(checks.Select(x => x.CheckedByUserId));

        var rows = checks.Select(x => new List<string>
        {
            Stamp(x.CheckedTimestamp), clinicians.GetValueOrDefault(x.ClinicianId, "—"), x.ListName, x.Source.ToString(), x.Outcome.ToString(),
            x.CheckedByUserId is { } id ? staff.GetValueOrDefault(id, "—") : "Automatic", x.Detail ?? string.Empty,
        }).ToList();

        return await Emit(caller, query.Format, "exclusion-screening", "Exclusion screening", $"Every check run in the last {query.Days} days",
            "Each check of an exclusion list: which list, what it found, when, and who ran it.",
            ["Checked at", "Clinician", "List", "Source", "Outcome", "Checked by", "Detail"], rows, $"{{\"days\":{query.Days}}}");
    }

    public async Task<ExportFile> GetVerificationActivity(WindowReportQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var since = _dateService.CurrentDate.AddDays(-query.Days);

        var checks = await _context.Verification.AsNoTracking()
            .Where(x => x.CheckedTimestamp >= since)
            .OrderByDescending(x => x.CheckedTimestamp)
            .Select(x => new { x.CheckedTimestamp, x.Source, x.Status, x.CheckedByUserId, x.Credential.Type, x.Credential.SubType, x.Credential.ClinicianId })
            .ToListAsync();
        var clinicians = await NamesOf(checks.Select(x => x.ClinicianId));
        var staff = await StaffNamesOf(checks.Select(x => x.CheckedByUserId));

        var rows = checks.Select(x => new List<string>
        {
            Stamp(x.CheckedTimestamp), clinicians.GetValueOrDefault(x.ClinicianId, "—"), TypeText(x.Type, x.SubType), x.Source.ToString(), x.Status.ToString(),
            x.CheckedByUserId is { } id ? staff.GetValueOrDefault(id, "—") : "Automatic",
        }).ToList();

        return await Emit(caller, query.Format, "verification-activity", "Verification activity", $"Every check recorded in the last {query.Days} days",
            "Who checked which credential, against which source, and the result.",
            ["Checked at", "Clinician", "Credential", "Source", "Result", "Checked by"], rows, $"{{\"days\":{query.Days}}}");
    }

    public async Task<ExportFile> GetPacketAccess(WindowReportQueryModel query)
    {
        query.Validate();
        var caller = await GetCallerStaff(Readers);
        var since = _dateService.CurrentDate.AddDays(-query.Days);

        var views = await _context.PacketAccess.AsNoTracking()
            .Where(x => x.AccessedTimestamp >= since)
            .OrderByDescending(x => x.AccessedTimestamp)
            .Select(x => new { x.AccessedTimestamp, x.IpAddress, x.CredentialDocumentId, x.Packet.Title, x.Packet.Clinician.FirstName, x.Packet.Clinician.LastName })
            .ToListAsync();
        var documentIds = views.Where(x => x.CredentialDocumentId != null).Select(x => x.CredentialDocumentId!.Value).Distinct().ToList();
        var files = await _context.CredentialDocument.AsNoTracking().Where(x => documentIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FileName);

        var rows = views.Select(x => new List<string>
        {
            Stamp(x.AccessedTimestamp), x.Title, $"{x.FirstName} {x.LastName}".Trim(), x.IpAddress ?? "—",
            x.CredentialDocumentId is { } id ? $"Downloaded {files.GetValueOrDefault(id, "a file")}" : "Opened the packet or its PDF",
        }).ToList();

        return await Emit(caller, query.Format, "packet-access", "Packet access", $"Every view and download in the last {query.Days} days",
            "Each time a facility opened a shared packet or downloaded something from it.",
            ["When", "Packet", "Clinician", "Address", "What"], rows, $"{{\"days\":{query.Days}}}");
    }

    private async Task<Dictionary<Guid, string>> NamesOf(IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();
        return (await _context.Clinician.AsNoTracking().Where(x => wanted.Contains(x.Id)).ToListAsync()).ToDictionary(x => x.Id, Name);
    }

    private async Task<Dictionary<Guid, string>> StaffNamesOf(IEnumerable<Guid?> ids)
    {
        var wanted = ids.OfType<Guid>().Distinct().ToList();
        return await _context.StaffUser.AsNoTracking().Where(x => wanted.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DisplayName);
    }
}
