using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;

namespace Nullref.CredentialVault.MockData;

/// <summary>
/// Builds the demo dataset: five brands, four staff seats (one per role), about 200 clinicians, about 1,500 credentials with
/// their verification history, the exclusion checks (three confirmed hits and five clinicians waiting on a manual review),
/// expiry and exclusion alerts, referee requests, and ready-made credential packets with openable links.
/// </summary>
/// <remarks>
/// <para>
/// <b>All mock data lives in this project only.</b> Every other project assumes the database holds real data. Every name, NPI,
/// license number and address here is fictional.
/// </para>
/// <para>
/// <b>Reproducible.</b> One seeded mulberry32 generator drives every choice, so a reseed gives the same people, the same
/// credentials and the same packet and referee links. Dates are offsets from <c>today</c> (the real current date unless a
/// caller passes one), so a database seeded months from now still has credentials expiring "in 12 days". Row ids are random
/// (the entity key setters are internal); nothing a demo needs written down depends on them.
/// </para>
/// <para>
/// <b>The dataset is shaped, not uniform.</b> A fixed number of credentials are forced into each interesting bucket (expiring
/// inside 30 days, expired, awaiting verification, discrepancy) so the dashboard, queue and grid all have something to show,
/// and the remainder are verified with expiry dates well in the future.
/// </para>
/// <para>
/// <b>Unverified:</b> not compiled or run (no .NET SDK was available when it was written).
/// </para>
/// </remarks>
public static partial class MockDataSeeder
{
    private const int RandomSeed = 20261024;

    public const int ClinicianCount = 200;

    /// <summary>Clinicians with no NPI yet: the automated exclusion check cannot run for them, so each is a manual review.</summary>
    public const int ManualReviewClinicians = 5;

    /// <summary>Clinicians confirmed on an exclusion list.</summary>
    public const int ExclusionHitClinicians = 3;

    /// <summary>Credentials forced to expire within 30 days.</summary>
    public const int ExpiringWithin30Days = 36;

    /// <summary>Shared by every seeded login. Meets <c>PasswordPolicy</c> (10+ characters, a letter and a number).</summary>
    public const string MockPassword = "test-password-1";

    public const string AdminEmail = "admin@test.com";
    public const string CredentialerEmail = "credentialer@test.com";
    public const string RecruiterEmail = "recruiter@test.com";
    public const string ViewerEmail = "viewer@test.com";

    /// <summary>Clinician logins are <c>clinician1@test.com</c> to <c>clinician{ClinicianCount}@test.com</c>.</summary>
    public static string ClinicianEmail(int index) => $"clinician{index}@test.com";

    /// <summary>
    /// The alert dedupe key the expiry sweep uses (<c>MonitoringSweeps.AlertFor</c>). Duplicated here because that method is
    /// internal; a test in Services.Core.Tests pins the two together so a change to one fails until the other follows.
    /// </summary>
    public static string ExpiryAlertKey(Guid credentialId, DateTime expiry, string bracket)
        => $"exp:{credentialId}:{expiry:yyyyMMdd}:{bracket}";

    /// <summary>The key the exclusion check uses for a listing alert (<c>ExclusionCheckService</c>).</summary>
    public static string ExclusionAlertKey(Guid clinicianId, string listName, DateTime day)
        => $"excl:{clinicianId}:{listName}:{day:yyyyMMdd}";

    /// <summary>A link a demo can open: what it is, and the path to open on the website or API.</summary>
    public sealed record DemoLink(string Description, string Path);

    public sealed class MockDataResult
    {
        public int Brands { get; set; }
        public int StaffUsers { get; set; }
        public int Clinicians { get; set; }
        public int Credentials { get; set; }
        public int Verifications { get; set; }
        public int ExclusionChecks { get; set; }
        public int Alerts { get; set; }
        public int ReferenceRequests { get; set; }
        public int Packets { get; set; }
        public int Facilities { get; set; }
        public int Assignments { get; set; }
        public int Messages { get; set; }
        public int Snapshots { get; set; }
        public bool Skipped { get; set; }
        public List<DemoLink> Links { get; } = [];
    }

    /// <summary>
    /// Seeds <paramref name="context"/>. With <paramref name="purgeData"/> false and clinicians already present, nothing is
    /// written (the logins would collide) and the result says so.
    /// </summary>
    public static MockDataResult Seed(DataContext context, bool purgeData = true, DateTime? today = null, ILogger? logger = null)
    {
        var result = new MockDataResult();
        var now = today ?? DateTime.UtcNow;
        var day = now.Date;

        if (purgeData)
        {
            logger?.LogInformation("Purging existing data...");
            Purge(context);
        }
        else if (context.Clinician.Any() || context.StaffUser.Any())
        {
            logger?.LogWarning("The database already holds data and PurgeData is false; nothing was seeded.");
            result.Skipped = true;
            return result;
        }

        var rng = Mulberry32(RandomSeed);
        var passwordHash = PasswordHasher.Hash(MockPassword);

        var brands = AddBrands(context);
        var staff = AddStaff(context, passwordHash);
        result.Brands = brands.Count;
        result.StaffUsers = staff.Count;
        var credentialer = staff[StaffRoleConstants.Credentialer];

        logger?.LogInformation("Seeding {Count} clinicians...", ClinicianCount);
        var clinicians = AddClinicians(context, brands, passwordHash, rng, day);
        result.Clinicians = clinicians.Count;
        context.SaveChanges();

        logger?.LogInformation("Seeding credentials and verification history...");
        var credentials = AddCredentials(context, clinicians, credentialer.Id, rng, now);
        result.Credentials = credentials.Count;
        context.SaveChanges();
        result.Verifications = context.Verification.Local.Count;

        logger?.LogInformation("Seeding exclusion checks...");
        AddExclusionChecks(context, clinicians, credentials, credentialer.Id, rng, now);
        context.SaveChanges();
        result.ExclusionChecks = context.ExclusionCheck.Local.Count;

        logger?.LogInformation("Seeding alerts, references and packets...");
        AddAlerts(context, credentials, credentialer.Id, rng, now);
        AddReferences(context, clinicians, credentials, credentialer.Id, rng, now, result);
        AddPackets(context, clinicians, credentials, credentialer.Id, rng, now, result);
        context.SaveChanges();

        logger?.LogInformation("Seeding facilities, assignments, messages, screening, checklists, integrations and 26 weeks of snapshots...");
        AddExpansion(context, new Base(clinicians, credentials, staff, brands, now), rng, result);

        result.Credentials = context.Credential.Local.Count;
        result.Alerts = context.Alert.Local.Count;
        result.ReferenceRequests = context.ReferenceRequest.Local.Count;
        result.Packets = context.Packet.Local.Count;
        return result;
    }

    // ------------------------------------------------------------------------------------------------ purge

    /// <summary>Deletes every row this seeder owns, children first. Leaves <c>NpiFeedCursor</c> alone: it is not demo data.</summary>
    private static void Purge(DataContext context)
    {
        context.VmsSubmission.RemoveRange(context.VmsSubmission);
        context.AssignmentGap.RemoveRange(context.AssignmentGap);
        context.AssignmentReadinessEvent.RemoveRange(context.AssignmentReadinessEvent);
        context.Assignment.RemoveRange(context.Assignment);
        context.RequirementItem.RemoveRange(context.RequirementItem.Where(x => x.RequirementSet.FacilityId != null));
        context.RequirementSet.RemoveRange(context.RequirementSet.Where(x => x.FacilityId != null));
        context.Facility.RemoveRange(context.Facility);
        context.Message.RemoveRange(context.Message);
        context.ContactPreference.RemoveRange(context.ContactPreference);
        context.ScreeningOrder.RemoveRange(context.ScreeningOrder);
        context.ChecklistAssignment.RemoveRange(context.ChecklistAssignment);
        context.Signature.RemoveRange(context.Signature);
        context.DocumentExtraction.RemoveRange(context.DocumentExtraction);
        context.CredentialRevision.RemoveRange(context.CredentialRevision);
        context.NursysEnrollment.RemoveRange(context.NursysEnrollment);
        context.RecordAccess.RemoveRange(context.RecordAccess);
        context.ReportExport.RemoveRange(context.ReportExport);
        context.IntegrationEvent.RemoveRange(context.IntegrationEvent);
        context.PartnerApiKey.RemoveRange(context.PartnerApiKey);
        context.MetricSnapshot.RemoveRange(context.MetricSnapshot);
        context.PacketAccess.RemoveRange(context.PacketAccess);
        context.PacketItem.RemoveRange(context.PacketItem);
        context.Packet.RemoveRange(context.Packet);
        context.Alert.RemoveRange(context.Alert);
        context.ReferenceRequest.RemoveRange(context.ReferenceRequest);
        context.ExclusionCheck.RemoveRange(context.ExclusionCheck);
        context.Verification.RemoveRange(context.Verification);
        context.CredentialDocument.RemoveRange(context.CredentialDocument);
        context.Credential.RemoveRange(context.Credential);
        context.PasswordResetToken.RemoveRange(context.PasswordResetToken);
        context.Clinician.RemoveRange(context.Clinician);
        context.StaffUser.RemoveRange(context.StaffUser);
        context.Brand.RemoveRange(context.Brand);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    // ------------------------------------------------------------------------------------------------ brands and staff

    private static List<Brand> AddBrands(DataContext context)
    {
        var brands = _brandNames.Select(name => new Brand { Name = name, IsActive = true }).ToList();
        context.Brand.AddRange(brands);
        context.SaveChanges();
        return brands;
    }

    private static Dictionary<StaffRoleConstants, StaffUser> AddStaff(DataContext context, string passwordHash)
    {
        var seats = new (StaffRoleConstants Role, string Email, string Name)[]
        {
            (StaffRoleConstants.Admin, AdminEmail, "Alex Admin"),
            (StaffRoleConstants.Credentialer, CredentialerEmail, "Casey Credentialer"),
            (StaffRoleConstants.Recruiter, RecruiterEmail, "Riley Recruiter"),
            (StaffRoleConstants.Viewer, ViewerEmail, "Vic Viewer"),
            (StaffRoleConstants.Executive, ExecutiveEmail, "Marcus Bell"),
        };

        var result = new Dictionary<StaffRoleConstants, StaffUser>();
        foreach (var (role, email, name) in seats)
        {
            var user = new StaffUser { Email = email, DisplayName = name, PasswordHash = passwordHash, Role = role, IsActive = true };
            context.StaffUser.Add(user);
            result[role] = user;
        }

        context.SaveChanges();
        return result;
    }

    // ------------------------------------------------------------------------------------------------ clinicians

    private sealed class Seeded
    {
        public required Clinician Clinician { get; init; }
        public required int Index { get; init; }
        public required bool IsPhysician { get; init; }
        public required bool CanPrescribe { get; init; }
        public required bool IsNurse { get; init; }
    }

    private static List<Seeded> AddClinicians(DataContext context, List<Brand> brands, string passwordHash, Func<double> rng, DateTime day)
    {
        var seeded = new List<Seeded>(ClinicianCount);
        var usedNpis = new HashSet<string>();

        // The last five clinicians have no NPI yet. They are the manual-review cases.
        var firstWithoutNpi = ClinicianCount - ManualReviewClinicians;

        for (var i = 1; i <= ClinicianCount; i++)
        {
            var profession = PickShare(_professions, rng);
            var first = Pick(_firstNames, rng);
            var last = Pick(_lastNames, rng);

            var clinician = new Clinician
            {
                Npi = i <= firstWithoutNpi ? NextNpi(rng, usedNpis) : null,
                FirstName = first,
                LastName = last,
                Profession = profession,
                Email = ClinicianEmail(i),
                Phone = $"555-01{(int)(rng() * 100):D2}",
                BrandId = brands[(i - 1) % brands.Count].Id,
                PasswordHash = passwordHash,
                IsActive = true,
                IsDemo = true,
            };
            context.Clinician.Add(clinician);

            seeded.Add(new Seeded
            {
                Clinician = clinician,
                Index = i,
                IsPhysician = profession == "Physician",
                CanPrescribe = profession is "Physician" or "Nurse Practitioner" or "Physician Assistant",
                IsNurse = profession is "Registered Nurse" or "Nurse Practitioner" or "CRNA",
            });
        }

        return seeded;
    }

    /// <summary>
    /// A syntactically valid NPI that no real provider holds: it starts with 9, and real NPIs start with 1 or 2. The last digit
    /// is the Luhn check digit over "80840" plus the first nine, matching <see cref="NpiNumber.IsValid"/>.
    /// </summary>
    private static string NextNpi(Func<double> rng, HashSet<string> used)
    {
        while (true)
        {
            var body = "9" + string.Concat(Enumerable.Range(0, 8).Select(_ => (char)('0' + (int)(rng() * 10))));
            var npi = body + CheckDigit(body);
            if (used.Add(npi) && NpiNumber.IsValid(npi)) return npi;
        }
    }

    private static char CheckDigit(string nineDigits)
    {
        var digits = "80840" + nineDigits;
        var sum = 0;
        var alternate = true; // the check digit itself is the rightmost, so the first digit from the right here doubles
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var d = digits[i] - '0';
            if (alternate)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            alternate = !alternate;
        }
        return (char)('0' + (10 - sum % 10) % 10);
    }

    // ------------------------------------------------------------------------------------------------ credentials

    /// <summary>What a credential is made to look like. Forced buckets come first; everything else is <see cref="Healthy"/>.</summary>
    private enum Scenario
    {
        Healthy,
        ExpiringSoon,   // verified, expires in 3 to 29 days
        ExpiringLater,  // verified, expires in 31 to 89 days
        Expired,        // verified once, expiry passed 1 to 60 days ago
        Unverified,     // entered, never checked
        PendingManual,  // a manual check was started and not finished
        Discrepancy,    // a source disagrees
        NotFound,       // an automated source has no record (does not make it invalid)
        Rejected,       // a person looked at the issuer and it does not hold
    }

    private sealed record Plan(Seeded Owner, CredentialTypeConstants Type, string? State);

    private static List<Credential> AddCredentials(DataContext context, List<Seeded> clinicians, Guid credentialerId, Func<double> rng, DateTime now)
    {
        // 1. Decide which credentials exist.
        var plans = new List<Plan>();
        foreach (var c in clinicians)
        {
            var licenseCount = 2 + (int)(rng() * 3); // 2 to 4, mean 3
            foreach (var state in _states.OrderBy(_ => rng()).Take(licenseCount))
                plans.Add(new Plan(c, CredentialTypeConstants.StateLicense, state.Code));

            if (c.IsPhysician) plans.Add(new Plan(c, CredentialTypeConstants.BoardCertification, null));
            if (c.CanPrescribe && rng() < 0.85) plans.Add(new Plan(c, CredentialTypeConstants.DeaRegistration, null));
            plans.Add(new Plan(c, CredentialTypeConstants.LifeSupportCertificate, null));
            if (c.IsPhysician || c.IsNurse) { if (rng() < 0.6) plans.Add(new Plan(c, CredentialTypeConstants.LifeSupportCertificate, null)); }
            plans.Add(new Plan(c, CredentialTypeConstants.ExclusionStatus, null));
            if (rng() < 0.45) plans.Add(new Plan(c, CredentialTypeConstants.SupportingDocument, null));
        }

        // 2. Assign scenarios: the forced buckets are drawn without replacement from credentials that carry an expiry date.
        //    ExclusionStatus is handled by AddExclusionChecks and is always healthy here.
        var eligible = plans.Select((p, i) => (p, i))
            .Where(x => x.p.Type is not (CredentialTypeConstants.ExclusionStatus or CredentialTypeConstants.SupportingDocument))
            .OrderBy(_ => rng())
            .Select(x => x.i)
            .ToList();

        var scenarios = new Scenario[plans.Count];
        var cursor = 0;
        void Assign(Scenario scenario, int count)
        {
            for (var n = 0; n < count && cursor < eligible.Count; n++) scenarios[eligible[cursor++]] = scenario;
        }

        Assign(Scenario.ExpiringSoon, ExpiringWithin30Days);
        Assign(Scenario.ExpiringLater, 40);
        Assign(Scenario.Expired, 14);
        Assign(Scenario.Unverified, 70);
        Assign(Scenario.PendingManual, 24);
        Assign(Scenario.Discrepancy, 8);
        Assign(Scenario.NotFound, 10);
        Assign(Scenario.Rejected, 3);

        // 3. Build the rows.
        var credentials = new List<Credential>(plans.Count);
        for (var i = 0; i < plans.Count; i++)
            credentials.Add(Build(context, plans[i], scenarios[i], credentialerId, rng, now));

        return credentials;
    }

    private static Credential Build(DataContext context, Plan plan, Scenario scenario, Guid credentialerId, Func<double> rng, DateTime now)
    {
        var day = now.Date;
        var number = Number(plan, rng);
        var expiry = ExpiryFor(plan.Type, scenario, rng, day);
        var issue = plan.Type == CredentialTypeConstants.SupportingDocument ? (DateTime?)null : day.AddDays(-(int)(400 + rng() * 2000));

        var credential = new Credential
        {
            ClinicianId = plan.Owner.Clinician.Id,
            Type = plan.Type,
            IssuingBody = IssuingBody(plan, rng),
            IssuingState = plan.State,
            Number = number,
            IssueDate = issue,
            ExpiryDate = expiry,
        };

        // The latest verification decides the status; the same rule the API uses computes it.
        var (verificationStatus, source) = VerificationFor(plan, scenario, rng);
        if (verificationStatus is { } vs)
        {
            var checkedAt = scenario == Scenario.Expired
                ? day.AddDays(-(int)(90 + rng() * 200))
                : now.AddDays(-(int)(2 + rng() * 120)).AddHours(-(int)(rng() * 8));

            var verification = new Verification
            {
                Credential = credential,
                Source = source,
                Status = vs,
                CheckedTimestamp = checkedAt,
                CheckedByUserId = source == VerificationSourceConstants.Manual ? credentialerId : null,
                Notes = NotesFor(vs, source, scenario),
            };
            context.Verification.Add(verification);
        }

        credential.Status = CredentialStatusRules.Compute(verificationStatus, verificationStatus is null ? null : source, expiry, now);
        credential.StatusTimestamp = now;
        context.Credential.Add(credential);
        return credential;
    }

    private static (VerificationStatusConstants? Status, VerificationSourceConstants Source) Outcome(VerificationStatusConstants? status, VerificationSourceConstants source)
        => (status, source);

    private static (VerificationStatusConstants? Status, VerificationSourceConstants Source) VerificationFor(Plan plan, Scenario scenario, Func<double> rng)
    {
        // The exclusion credential's history comes from the exclusion checks, and a supporting document is never checked.
        if (plan.Type is CredentialTypeConstants.ExclusionStatus or CredentialTypeConstants.SupportingDocument)
            return Outcome(null, VerificationSourceConstants.Unknown);

        // State licenses are the type with an automated source (the NPPES record on NpiData); the rest are checked by a person.
        var automatedPossible = plan.Type == CredentialTypeConstants.StateLicense && plan.Owner.Clinician.Npi is not null;
        var source = automatedPossible && rng() < 0.6 ? VerificationSourceConstants.NpiDataStateBoard : VerificationSourceConstants.Manual;

        switch (scenario)
        {
            case Scenario.Unverified:
                return Outcome(null, VerificationSourceConstants.Unknown);
            case Scenario.PendingManual:
                return Outcome(VerificationStatusConstants.Pending, VerificationSourceConstants.Manual);
            case Scenario.Discrepancy:
                return Outcome(VerificationStatusConstants.Discrepancy, source);
            case Scenario.NotFound:
                // Only an automated source can say "no record"; anything else that lands here is simply waiting on a person.
                return automatedPossible
                    ? Outcome(VerificationStatusConstants.NotFoundInSource, VerificationSourceConstants.NpiDataStateBoard)
                    : Outcome(VerificationStatusConstants.Pending, VerificationSourceConstants.Manual);
            case Scenario.Rejected:
                return Outcome(VerificationStatusConstants.NotFoundInSource, VerificationSourceConstants.Manual);
            default:
                return Outcome(VerificationStatusConstants.Verified, source);
        }
    }

    private static DateTime? ExpiryFor(CredentialTypeConstants type, Scenario scenario, Func<double> rng, DateTime day) => type switch
    {
        CredentialTypeConstants.ExclusionStatus => null,
        CredentialTypeConstants.SupportingDocument => rng() < 0.5 ? day.AddDays(200 + (int)(rng() * 800)) : null,
        _ => scenario switch
        {
            Scenario.ExpiringSoon => day.AddDays(3 + (int)(rng() * 27)),
            Scenario.ExpiringLater => day.AddDays(31 + (int)(rng() * 59)),
            Scenario.Expired => day.AddDays(-(1 + (int)(rng() * 60))),
            _ => day.AddDays(120 + (int)(rng() * 900)),
        },
    };

    private static string Number(Plan plan, Func<double> rng) => plan.Type switch
    {
        CredentialTypeConstants.StateLicense => $"{plan.State}-{(int)(10000 + rng() * 89999)}",
        CredentialTypeConstants.BoardCertification => $"BC-{(int)(100000 + rng() * 899999)}",
        CredentialTypeConstants.DeaRegistration => $"X{(char)('A' + (int)(rng() * 26))}{(int)(1000000 + rng() * 8999999)}",
        CredentialTypeConstants.LifeSupportCertificate => $"LS-{(int)(1000000 + rng() * 8999999)}",
        CredentialTypeConstants.ExclusionStatus => "n/a",
        _ => $"DOC-{(int)(1000 + rng() * 8999)}",
    };

    private static string IssuingBody(Plan plan, Func<double> rng) => plan.Type switch
    {
        CredentialTypeConstants.StateLicense => plan.Owner.IsNurse && !plan.Owner.IsPhysician
            ? $"{_states.First(s => s.Code == plan.State).Name} Board of Nursing"
            : $"{_states.First(s => s.Code == plan.State).Name} Medical Board",
        CredentialTypeConstants.BoardCertification => Pick(_boards, rng),
        CredentialTypeConstants.DeaRegistration => "U.S. Drug Enforcement Administration",
        CredentialTypeConstants.LifeSupportCertificate => Pick(_lifeSupportBodies, rng),
        CredentialTypeConstants.ExclusionStatus => "Federal and state exclusion lists",
        _ => "Uploaded by clinician",
    };

    private static string? NotesFor(VerificationStatusConstants status, VerificationSourceConstants source, Scenario scenario) => status switch
    {
        VerificationStatusConstants.Verified when source == VerificationSourceConstants.Manual => "Confirmed with the issuer. Evidence recorded.",
        VerificationStatusConstants.Verified => "Matched a board row on the clinician's NPPES record.",
        VerificationStatusConstants.Pending => "Waiting on the issuer to reply.",
        VerificationStatusConstants.Discrepancy => "The board record shows a different expiry date than the one entered.",
        VerificationStatusConstants.NotFoundInSource when source == VerificationSourceConstants.Manual => "The issuer has no record under this number.",
        VerificationStatusConstants.NotFoundInSource => "Not present in the automated data set; this does not mean the credential is invalid. Needs a manual check.",
        _ => null,
    };

    // ------------------------------------------------------------------------------------------------ exclusion checks

    private static readonly string[] _exclusionLists = ["OIG LEIE", "SAM.gov"];

    private static void AddExclusionChecks(DataContext context, List<Seeded> clinicians, List<Credential> credentials, Guid credentialerId, Func<double> rng, DateTime now)
    {
        var withNpi = clinicians.Where(c => c.Clinician.Npi is not null).ToList();
        var withoutNpi = clinicians.Where(c => c.Clinician.Npi is null).ToList();
        var listed = withNpi.OrderBy(_ => rng()).Take(ExclusionHitClinicians).Select(c => c.Clinician.Id).ToHashSet();

        foreach (var c in clinicians)
        {
            var checkedAt = now.AddDays(-(1 + (int)(rng() * 20))).AddHours(-(int)(rng() * 10));
            var exclusionCredential = credentials.First(x => x.ClinicianId == c.Clinician.Id && x.Type == CredentialTypeConstants.ExclusionStatus);

            if (c.Clinician.Npi is null)
            {
                // No NPI, so the lists cannot be searched automatically: one open manual-review row per list.
                foreach (var list in _exclusionLists)
                    context.ExclusionCheck.Add(Row(c, list, VerificationSourceConstants.Manual, ExclusionOutcomeConstants.ManualReviewNeeded, checkedAt,
                        "No NPI on file. Search the list by name and record the result.", null));

                SetExclusionCredential(context, exclusionCredential, VerificationStatusConstants.Pending, VerificationSourceConstants.Manual, checkedAt, null, now);
                continue;
            }

            var isListed = listed.Contains(c.Clinician.Id);
            foreach (var list in _exclusionLists)
            {
                var hit = isListed && list == "OIG LEIE";
                context.ExclusionCheck.Add(Row(c, list, VerificationSourceConstants.NpiDataExclusion,
                    hit ? ExclusionOutcomeConstants.Listed : ExclusionOutcomeConstants.Clear, checkedAt,
                    hit ? "Excluded under section 1128(a)(1) (conviction of a program-related crime)." : null, null));
            }

            if (isListed)
                SetExclusionCredential(context, exclusionCredential, VerificationStatusConstants.Discrepancy, VerificationSourceConstants.NpiDataExclusion, checkedAt, "OIG LEIE: Listed", now);
            else
                SetExclusionCredential(context, exclusionCredential, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataExclusion, checkedAt, "OIG LEIE: Clear; SAM.gov: Clear", now);
        }

        // A hit raises an alert the same way the service does.
        foreach (var id in listed)
        {
            var who = clinicians.First(c => c.Clinician.Id == id).Clinician;
            var credential = credentials.First(x => x.ClinicianId == id && x.Type == CredentialTypeConstants.ExclusionStatus);
            context.Alert.Add(new Alert
            {
                ClinicianId = id,
                CredentialId = credential.Id,
                Type = AlertTypeConstants.ExclusionHit,
                Message = $"{who.FirstName} {who.LastName} is listed on OIG LEIE.",
                DedupeKey = ExclusionAlertKey(id, "OIG LEIE", now),
                RaisedTimestamp = now.AddDays(-1),
            });
        }
    }

    private static ExclusionCheck Row(Seeded c, string list, VerificationSourceConstants source, ExclusionOutcomeConstants outcome, DateTime checkedAt, string? detail, Guid? by)
        => new()
        {
            ClinicianId = c.Clinician.Id,
            ListName = list,
            Source = source,
            Outcome = outcome,
            CheckedTimestamp = checkedAt,
            CheckedByUserId = by,
            Detail = detail,
        };

    private static void SetExclusionCredential(DataContext context, Credential credential, VerificationStatusConstants status, VerificationSourceConstants source, DateTime checkedAt, string? notes, DateTime now)
    {
        context.Verification.Add(new Verification
        {
            Credential = credential,
            Source = source,
            Status = status,
            CheckedTimestamp = checkedAt,
            Notes = notes,
        });
        credential.Status = CredentialStatusRules.Compute(status, source, null, now);
        credential.StatusTimestamp = now;
    }

    // ------------------------------------------------------------------------------------------------ alerts

    private static void AddAlerts(DataContext context, List<Credential> credentials, Guid credentialerId, Func<double> rng, DateTime now)
    {
        var day = now.Date;
        foreach (var credential in credentials)
        {
            if (credential.ExpiryDate is not { } expiry) continue;
            var days = (expiry.Date - day).Days;

            (AlertTypeConstants Type, string Bracket)? alert = days switch
            {
                < 0 => (AlertTypeConstants.Expired, "expired"),
                <= 7 => (AlertTypeConstants.Expiring7Days, "7"),
                <= 30 => (AlertTypeConstants.Expiring30Days, "30"),
                <= 60 => (AlertTypeConstants.Expiring60Days, "60"),
                <= 90 => (AlertTypeConstants.Expiring90Days, "90"),
                _ => null,
            };
            if (alert is not { } a) continue;

            // Alerts are only for credentials a person is relying on: skip ones that were never verified.
            if (credential.Status is CredentialStatusConstants.Unverified or CredentialStatusConstants.Rejected or CredentialStatusConstants.Flagged) continue;

            var acknowledged = rng() < 0.25;
            context.Alert.Add(new Alert
            {
                ClinicianId = credential.ClinicianId,
                CredentialId = credential.Id,
                Type = a.Type,
                Message = a.Type == AlertTypeConstants.Expired
                    ? $"{credential.Type} {credential.Number} expired on {expiry:yyyy-MM-dd}."
                    : $"{credential.Type} {credential.Number} expires on {expiry:yyyy-MM-dd}.",
                DedupeKey = ExpiryAlertKey(credential.Id, expiry, a.Bracket),
                RaisedTimestamp = now.AddDays(-(int)(rng() * 5)),
                AcknowledgedByUserId = acknowledged ? credentialerId : null,
                AcknowledgedTimestamp = acknowledged ? now.AddDays(-(int)(rng() * 2)) : null,
            });
        }
    }

    // ------------------------------------------------------------------------------------------------ references

    private static void AddReferences(DataContext context, List<Seeded> clinicians, List<Credential> credentials, Guid credentialerId, Func<double> rng, DateTime now, MockDataResult result)
    {
        var statuses = new[]
        {
            ReferenceStatusConstants.Requested, ReferenceStatusConstants.Requested, ReferenceStatusConstants.Received,
            ReferenceStatusConstants.Verified, ReferenceStatusConstants.Verified, ReferenceStatusConstants.Declined, ReferenceStatusConstants.Expired,
        };

        var demoLinkAdded = false;
        foreach (var c in clinicians.Take(60))
        {
            var count = 1 + (rng() < 0.4 ? 1 : 0);
            for (var n = 0; n < count; n++)
            {
                var status = statuses[(int)(rng() * statuses.Length)];
                var token = Token(rng);
                // A link lives 14 days: everything except an Expired request was sent inside that window.
                var requested = status == ReferenceStatusConstants.Expired
                    ? now.AddDays(-(int)(16 + rng() * 20))
                    : now.AddDays(-(int)(1 + rng() * 11));
                var responded = status is ReferenceStatusConstants.Received or ReferenceStatusConstants.Verified or ReferenceStatusConstants.Declined
                    ? requested.AddDays(1 + (int)(rng() * 4))
                    : (DateTime?)null;

                var name = $"{Pick(_refereeFirst, rng)} {Pick(_refereeLast, rng)}";
                var request = new ReferenceRequest
                {
                    ClinicianId = c.Clinician.Id,
                    RefereeName = name,
                    RefereeEmail = $"{name.ToLowerInvariant().Replace(' ', '.')}@example.org",
                    TokenHash = SecureToken.Hash(token),
                    Status = status,
                    RequestedTimestamp = requested,
                    // An Expired request is past its link lifetime; the rest are inside it.
                    ExpiresTimestamp = requested.AddDays(14),
                    RespondedTimestamp = responded,
                    VerifiedByUserId = status == ReferenceStatusConstants.Verified ? credentialerId : null,
                    Responses = status is ReferenceStatusConstants.Received or ReferenceStatusConstants.Verified
                        ? new ReferenceResponses
                        {
                            Relationship = Pick(_relationships, rng),
                            HowLong = Pick(_durations, rng),
                            Rating = 4 + (int)(rng() * 2),
                            WouldRecommend = true,
                            Comments = Pick(_positiveComments, rng),
                        }
                        : null,
                };
                context.ReferenceRequest.Add(request);

                // One open link whose token the harness prints, so the public referee form can be demonstrated.
                if (!demoLinkAdded && status == ReferenceStatusConstants.Requested)
                {
                    result.Links.Add(new DemoLink($"Referee form for {c.Clinician.FirstName} {c.Clinician.LastName} ({name})", $"/r/{token}"));
                    demoLinkAdded = true;
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------------ packets

    private static void AddPackets(DataContext context, List<Seeded> clinicians, List<Credential> credentials, Guid credentialerId, Func<double> rng, DateTime now, MockDataResult result)
    {
        // Clinicians with at least three credentials a packet may carry (Verified, or Expiring).
        var carriable = credentials
            .Where(x => x.Status is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring
                        && x.Type is not (CredentialTypeConstants.ExclusionStatus or CredentialTypeConstants.SupportingDocument))
            .GroupBy(x => x.ClinicianId)
            .Where(g => g.Count() >= 3)
            .ToList();

        // (title suffix, lifetime state)
        var shapes = new[] { "open", "open", "open", "viewed", "viewed", "revoked", "expired" };

        for (var i = 0; i < shapes.Length && i < carriable.Count; i++)
        {
            var group = carriable[(int)(rng() * carriable.Count)];
            var owner = clinicians.First(c => c.Clinician.Id == group.Key).Clinician;
            var shape = shapes[i];
            var token = Token(rng);
            var created = now.AddDays(-(shape == "expired" ? 40 : 1 + (int)(rng() * 6)));

            var packet = new Packet
            {
                ClinicianId = owner.Id,
                Title = $"Credentials for {owner.FirstName} {owner.LastName}",
                RecipientNote = Pick(_recipients, rng),
                TokenHash = SecureToken.Hash(token),
                ExpiresTimestamp = shape == "expired" ? created.AddDays(30) : now.AddDays(10 + (int)(rng() * 20)),
                RevokedTimestamp = shape == "revoked" ? now.AddDays(-1) : null,
                CreatedByUserId = credentialerId,
            };
            context.Packet.Add(packet);

            var sort = 0;
            foreach (var credential in group.Take(6))
                context.PacketItem.Add(new PacketItem { Packet = packet, CredentialId = credential.Id, SortOrder = sort++ });

            if (shape is "viewed" or "revoked")
            {
                for (var v = 0; v < 1 + (int)(rng() * 3); v++)
                    context.PacketAccess.Add(new PacketAccess
                    {
                        Packet = packet,
                        AccessedTimestamp = created.AddHours(2 + v * 7),
                        IpAddress = $"203.0.113.{(int)(rng() * 250)}",
                        UserAgent = "Mozilla/5.0 (demo)",
                    });
            }

            if (shape != "expired" && shape != "revoked")
                result.Links.Add(new DemoLink($"Credential packet for {owner.FirstName} {owner.LastName} ({shape})", $"/p/{token}"));
            else
                result.Links.Add(new DemoLink($"Credential packet for {owner.FirstName} {owner.LastName} ({shape}; the link is refused)", $"/p/{token}"));
        }
    }

    // ------------------------------------------------------------------------------------------------ helpers

    /// <summary>
    /// A 256-bit URL-safe token drawn from the seeded generator, so a reseed yields the same links. Real tokens come from
    /// <see cref="SecureToken.Generate"/>; this one is only ever stored hashed, exactly as a real one is.
    /// </summary>
    private static string Token(Func<double> rng)
    {
        var bytes = new byte[32];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)(int)(rng() * 256);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static T Pick<T>(IReadOnlyList<T> items, Func<double> rng) => items[(int)(rng() * items.Count)];

    private static string PickShare(IReadOnlyList<(string Name, double CumulativeShare)> shares, Func<double> rng)
    {
        var roll = rng();
        foreach (var (name, share) in shares)
            if (roll < share) return name;
        return shares[^1].Name;
    }

    private static Func<double> Mulberry32(int seed)
    {
        var a = (uint)seed;
        return () =>
        {
            a += 0x6d2b79f5u;
            var t = a;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return ((t ^ (t >> 14)) >>> 0) / 4294967296.0;
        };
    }
}
