using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Assignment.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Compact.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Utilities;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Insight.Utilities;
using Nullref.CredentialVault.Infrastructure;
using Nullref.CredentialVault.Integrations.Vms.Services;

namespace Nullref.CredentialVault.MockData;

/// <summary>
/// The second half of the demo dataset (expansion plan step K1): facilities and requirement sets, about 160 assignments with
/// their gaps and readiness history, 26 weeks of metric snapshots, messages, health records, screening orders with signed
/// disclosures, checklists, compact licenses, integration activity and vendor-management submissions. Every figure is invented.
/// </summary>
/// <remarks>
/// Runs after the original seeding and draws from the same generator afterwards, so the earlier rows are unchanged by it.
/// Readiness comes from <see cref="AssignmentRules"/>, the rule the API uses, never typed in by hand.
/// </remarks>
public static partial class MockDataSeeder
{
    public const string ExecutiveEmail = "executive@test.com";

    /// <summary>The fictional facility the demo story is set at; its system asks for more information.</summary>
    public const string LakeviewFacilityName = "Lakeview Regional";

    public const string LakeviewVmsCode = SimulatedVmsConnector.NeedsInfoFacilityCode;

    public const int AssignmentTarget = 160;

    /// <summary>The first this many clinicians (the demo logins) are always given assignments.</summary>
    public const int DemoClinicianCount = 10;
    public const int SnapshotWeeks = 26;

    private sealed record FacilitySeed(string Name, string City, string State, VmsKindConstants Vms, string? Code);

    private static readonly FacilitySeed[] _facilities =
    [
        new("Riverbend Regional Medical Center", "Austin", "TX", VmsKindConstants.Generic, "VMS-RIVER-01"),
        new("Lakeshore Community Hospital", "Chicago", "IL", VmsKindConstants.None, null),
        new(LakeviewFacilityName, "Evanston", "IL", VmsKindConstants.Generic, LakeviewVmsCode),
        new("Coastal Pines Clinic", "Tampa", "FL", VmsKindConstants.None, null),
        new("Alder Creek Surgical Associates", "Sacramento", "CA", VmsKindConstants.None, null),
        new("Foothill Urgent Care Group", "San Diego", "CA", VmsKindConstants.Generic, "VMS-FOOT-03"),
        new("Harbor View Hospital", "Miami", "FL", VmsKindConstants.Generic, "VMS-HARB-04"),
        new("Hudson Valley Medical Center", "Albany", "NY", VmsKindConstants.None, null),
        new("Brazos Valley Health", "Houston", "TX", VmsKindConstants.None, null),
        new("Sunset Ridge Rehabilitation", "Fresno", "CA", VmsKindConstants.None, null),
        new("Empire Care Partners", "Buffalo", "NY", VmsKindConstants.None, null),
        new("Gulf Breeze Memorial", "Pensacola", "FL", VmsKindConstants.None, null),
    ];

    private sealed record SetSeed(string Profession, string Unit, bool Health);

    private sealed class Placed
    {
        public required Facility Facility { get; init; }
        public required FacilitySeed Seed { get; init; }
        public List<(RequirementSet Set, SetSeed Shape)> Sets { get; } = [];
    }

    /// <summary>What the expansion needs from the first half.</summary>
    private sealed record Base(
        List<Seeded> Clinicians, List<Credential> Credentials, Dictionary<StaffRoleConstants, StaffUser> Staff, List<Brand> Brands, DateTime Now);

    [ThreadStatic]
    private static Dictionary<object, DateTime>? _stamps;

    /// <summary>The audit columns have no public setter, so the dates rows "were created" are recorded here and applied after the first save.</summary>
    private static void Stamp(object entity, DateTime at) => (_stamps ??= [])[entity] = at;

    private static DateTime Made(object entity, DateTime fallback) => _stamps is not null && _stamps.TryGetValue(entity, out var at) ? at : fallback;

    private static void AddExpansion(DataContext context, Base b, Func<double> rng, MockDataResult result)
    {
        _stamps = [];
        try
        {
            AddExpansionRows(context, b, rng, result);
            foreach (var (entity, at) in _stamps)
                context.Entry(entity).Property("CreatedTimestamp").CurrentValue = at;
            context.SaveChanges();
        }
        finally
        {
            _stamps = null;
        }
    }

    private static void AddExpansionRows(DataContext context, Base b, Func<double> rng, MockDataResult result)
    {
        var day = b.Now.Date;
        var credentialer = b.Staff[StaffRoleConstants.Credentialer];

        BackdateRoster(context, b, rng);
        context.SaveChanges();

        var health = AddCompactAndHealth(context, b, credentialer.Id, rng);
        context.SaveChanges();

        var all = b.Credentials.Concat(health).ToList();

        var places = AddFacilities(context, rng);
        context.SaveChanges();
        result.Facilities = places.Count;

        var assignments = AddAssignments(context, b, all, places, rng);
        context.SaveChanges();
        result.Assignments = assignments.Count;

        AddScreeningAndChecklists(context, b, all, credentialer.Id, rng);
        context.SaveChanges();

        AddMessages(context, b, rng, result);
        context.SaveChanges();

        AddVmsSubmissions(context, assignments, places, credentialer.Id, b.Now, rng);
        AddIntegrationActivity(context, b, rng);
        context.SaveChanges();

        AddSnapshots(context, b.Brands, day, rng, result);

        // One Created revision per credential, screening and checklist records included, so the audit file has a starting point for all of them.
        AddRevisions(context, context.Credential.Local.ToList(), b);
        context.SaveChanges();
    }

    // ------------------------------------------------------------------------------------------------ the roster's history

    /// <summary>
    /// Gives each clinician a start date in the past and, for those cleared, a first-cleared date a few days or weeks later, with
    /// the earlier arrivals slower than the later ones, so "time to clear" reads as a gentle improvement.
    /// </summary>
    private static void BackdateRoster(DataContext context, Base b, Func<double> rng)
    {
        var byClinician = b.Credentials.GroupBy(x => x.ClinicianId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var c in b.Clinicians)
        {
            var age = 20 + (int)(rng() * 330);                       // days since they joined
            var created = b.Now.AddDays(-age);
            Stamp(c.Clinician, created);
            if (!byClinician.TryGetValue(c.Clinician.Id, out var held)) continue;
            foreach (var credential in held) Stamp(credential, created.AddMinutes(5));

            var cleared = held.All(x => x.Status is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring);
            if (!cleared) continue;

            var slow = 2 + age / 330.0 * 14;                          // joined long ago: about 16 days; recently: about 2
            var days = Math.Max(1, (int)(slow * (0.6 + rng() * 0.8)));
            var when = created.AddDays(days);
            if (when < b.Now) c.Clinician.FirstClearedTimestamp = when;
        }
    }

    private static void AddRevisions(DataContext context, List<Credential> credentials, Base b)
    {
        foreach (var credential in credentials)
        {
            context.CredentialRevision.Add(new CredentialRevision
            {
                CredentialId = credential.Id,
                ClinicianId = credential.ClinicianId,
                Kind = RevisionKindConstants.Created,
                RevisedTimestamp = Made(credential, b.Now),
                Type = credential.Type,
                SubType = credential.SubType,
                IssuingBody = credential.IssuingBody,
                IssuingState = credential.IssuingState,
                Number = credential.Number,
                IssueDate = credential.IssueDate,
                ExpiryDate = credential.ExpiryDate,
            });
        }
    }

    // ------------------------------------------------------------------------------------------------ compact and health

    private static List<Credential> AddCompactAndHealth(DataContext context, Base b, Guid credentialerId, Func<double> rng)
    {
        var implemented = CompactJurisdictionDefaults.ImplementedStates;
        var licensesByClinician = b.Credentials
            .Where(x => x.Type == CredentialTypeConstants.StateLicense)
            .GroupBy(x => x.ClinicianId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var health = new List<Credential>();
        var rnIndex = 0;
        foreach (var c in b.Clinicians)
        {
            var isRn = c.Clinician.Profession == "Registered Nurse";
            if (isRn && licensesByClinician.TryGetValue(c.Clinician.Id, out var licenses))
            {
                // One RN in three holds a multistate license from a compact state they are licensed in.
                if (rnIndex++ % 3 == 0)
                {
                    var home = licenses.FirstOrDefault(x => x.IssuingState is { } s && implemented.Contains(s));
                    if (home is not null)
                    {
                        home.IsMultistate = true;
                        home.CompactJurisdiction = home.IssuingState;
                    }
                }
            }

            if (!c.IsNurse) continue;

            if (rng() < 0.78)
            {
                var resulted = b.Now.Date.AddDays(-(int)(20 + rng() * 330));
                health.Add(HealthRecord(context, c, CredentialTypeConstants.TbTest, "TB (IGRA)", HealthResultConstants.Negative, resulted, resulted.AddYears(1), credentialerId, rng, b.Now));
            }

            if (rng() < 0.65)
            {
                var resulted = b.Now.Date.AddDays(-(int)(200 + rng() * 1500));
                health.Add(HealthRecord(context, c, CredentialTypeConstants.Immunization, "MMR", HealthResultConstants.Positive, resulted, null, credentialerId, rng, b.Now));
            }
        }

        return health;
    }

    private static Credential HealthRecord(
        DataContext context, Seeded owner, CredentialTypeConstants type, string subType, HealthResultConstants outcome,
        DateTime resulted, DateTime? expiry, Guid credentialerId, Func<double> rng, DateTime now)
    {
        var verified = rng() < 0.85;
        var credential = new Credential
        {
            ClinicianId = owner.Clinician.Id,
            Type = type,
            SubType = subType,
            Result = outcome,
            ResultDate = resulted,
            IssueDate = resulted,
            ExpiryDate = expiry,
        };
        Stamp(credential, resulted.AddDays(1) < now ? resulted.AddDays(1) : now.AddDays(-1));
        VerificationStatusConstants? status = verified ? VerificationStatusConstants.Verified : null;
        if (status is { } vs)
        {
            context.Verification.Add(new Verification
            {
                Credential = credential,
                Source = VerificationSourceConstants.Manual,
                Status = vs,
                CheckedTimestamp = Made(credential, now).AddDays(1) < now ? Made(credential, now).AddDays(1) : now.AddHours(-3),
                CheckedByUserId = credentialerId,
                Notes = "Record read and entered by the credentialing team.",
            });
        }

        credential.Status = CredentialStatusRules.Compute(status, status is null ? null : VerificationSourceConstants.Manual, expiry, now);
        credential.StatusTimestamp = now;
        context.Credential.Add(credential);
        return credential;
    }

    // ------------------------------------------------------------------------------------------------ facilities and sets

    private static readonly SetSeed[] _setShapes =
    [
        new("Physician", "Hospital medicine", false),
        new("Registered Nurse", "Med/Surg", true),
        new("Nurse Practitioner", "Primary care", false),
        new("Physician Assistant", "Urgent care", false),
        new("CRNA", "Anesthesia", false),
    ];

    private static List<Placed> AddFacilities(DataContext context, Func<double> rng)
    {
        var placed = new List<Placed>();
        for (var f = 0; f < _facilities.Length; f++)
        {
            var seed = _facilities[f];
            var facility = new Facility { Name = seed.Name, City = seed.City, State = seed.State, VmsKind = seed.Vms, VmsFacilityCode = seed.Code, IsActive = true };
            context.Facility.Add(facility);
            var place = new Placed { Facility = facility, Seed = seed };

            // Physician, RN and NP everywhere; every third facility also takes a PA, and every fourth a CRNA: two to four sets each.
            var shapes = new List<SetSeed> { _setShapes[0], _setShapes[1], _setShapes[2] };
            if (f % 3 == 0) shapes.Add(_setShapes[3]);
            else if (f % 4 == 1) shapes.Add(_setShapes[4]);

            foreach (var shape in shapes)
            {
                var set = new RequirementSet { FacilityId = facility.Id, Name = $"{seed.Name}: {shape.Profession}", Profession = shape.Profession, Unit = shape.Unit, IsActive = true };
                var order = 0;
                RequirementItem Line(CredentialTypeConstants type, string? sub = null, bool optional = false, bool compact = false, bool throughEnd = true, bool mustVerify = true) => new()
                {
                    RequirementSetId = set.Id, CredentialType = type, SubType = sub, IsOptional = optional, AcceptsCompactLicense = compact,
                    MustBeValidThroughAssignmentEnd = throughEnd, MustBeVerified = mustVerify, SortOrder = order++,
                };

                set.RequirementItemList.Add(Line(CredentialTypeConstants.StateLicense, compact: shape.Profession == "Registered Nurse"));
                if (shape.Profession == "Physician") set.RequirementItemList.Add(Line(CredentialTypeConstants.BoardCertification));
                if (shape.Profession is "Physician" or "Nurse Practitioner" or "Physician Assistant" or "CRNA")
                    set.RequirementItemList.Add(Line(CredentialTypeConstants.DeaRegistration, optional: shape.Profession is "Physician Assistant" or "CRNA"));
                set.RequirementItemList.Add(Line(CredentialTypeConstants.LifeSupportCertificate));
                set.RequirementItemList.Add(Line(CredentialTypeConstants.ExclusionStatus, throughEnd: false));
                if (shape.Health && f % 2 == 0) set.RequirementItemList.Add(Line(CredentialTypeConstants.TbTest, "TB (IGRA)"));
                if (shape.Health && f % 4 == 0) set.RequirementItemList.Add(Line(CredentialTypeConstants.Immunization, "MMR", throughEnd: false));

                context.RequirementSet.Add(set);
                place.Sets.Add((set, shape));
            }

            placed.Add(place);
        }

        return placed;
    }

    // ------------------------------------------------------------------------------------------------ assignments

    private static List<(Assignment Assignment, Placed Place)> AddAssignments(
        DataContext context, Base b, List<Credential> all, List<Placed> places, Func<double> rng)
    {
        var day = b.Now.Date;
        var implemented = CompactJurisdictionDefaults.ImplementedStates;
        var credentialsByClinician = all.GroupBy(x => x.ClinicianId).ToDictionary(g => g.Key, g => g.ToList());
        var licensedIn = b.Credentials
            .Where(x => x is { Type: CredentialTypeConstants.StateLicense, IssuingState: not null })
            .GroupBy(x => x.IssuingState!)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ClinicianId).Distinct().ToList());
        var byId = b.Clinicians.ToDictionary(x => x.Clinician.Id);

        // The mix: finished, running now, and coming up (some still being confirmed), plus a few cancelled.
        var plan = new List<AssignmentStatusConstants>();
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Completed, 45));
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Active, 40));
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Pending, 20));
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Submitted, 20));
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Confirmed, 30));
        plan.AddRange(Enumerable.Repeat(AssignmentStatusConstants.Cancelled, AssignmentTarget - plan.Count));

        var made = new List<(Assignment, Placed)>();
        var used = new HashSet<(Guid, Guid)>();

        // The first few clinicians are the ones a demo signs in as (clinician1@test.com and so on). Chance must not leave their
        // Assignments list empty, so each is given a running, a finished and an upcoming placement (as many as their profession has facilities for) before the random mix.
        foreach (var who in b.Clinicians.Where(x => x.Index <= DemoClinicianCount))
        {
            var licensedStates = (credentialsByClinician.TryGetValue(who.Clinician.Id, out var held) ? held : [])
                .Where(x => x is { Type: CredentialTypeConstants.StateLicense, IssuingState: not null })
                .Select(x => x.IssuingState!).ToHashSet();
            foreach (var status in new[] { AssignmentStatusConstants.Active, AssignmentStatusConstants.Completed, AssignmentStatusConstants.Confirmed })
            {
                // A facility in a state they are licensed in, that has a requirement set for their profession; failing that, any facility that does.
                var options = places
                    .Select(p => (Place: p, Match: p.Sets.Where(x => x.Shape.Profession == who.Clinician.Profession).ToList()))
                    .Where(x => x.Match.Count > 0 && !used.Contains((who.Clinician.Id, x.Place.Facility.Id)))
                    .OrderByDescending(x => licensedStates.Contains(x.Place.Seed.State))
                    .ThenBy(_ => rng())
                    .ToList();
                if (options.Count == 0) continue;
                var (chosen, matching) = options[0];
                used.Add((who.Clinician.Id, chosen.Facility.Id));
                var (set, shape) = matching[0];
                Make(status, chosen, set, shape, who);
            }
        }

        for (var i = 0; i < plan.Count && made.Count < AssignmentTarget; i++)
        {
            var status = plan[i];
            var place = places[i % places.Count];
            var (set, shape) = Pick(place.Sets, rng);
            if (!licensedIn.TryGetValue(place.Seed.State, out var pool)) continue;

            // Compact RNs can work in any implemented state, so they join the pool for nurse sets at implemented-state facilities.
            var candidates = pool.Where(id => byId[id].Clinician.Profession == shape.Profession).ToList();
            if (shape.Profession == "Registered Nurse" && implemented.Contains(place.Seed.State))
                candidates.AddRange(b.Clinicians.Where(x => x.Clinician.Profession == "Registered Nurse"
                    && credentialsByClinician[x.Clinician.Id].Any(c => c.IsMultistate && c.IssuingState is { } s && implemented.Contains(s)))
                    .Select(x => x.Clinician.Id));
            if (candidates.Count == 0) continue;

            Seeded? who = null;
            for (var attempt = 0; attempt < 6 && who is null; attempt++)
            {
                var id = Pick(candidates, rng);
                if (used.Add((id, place.Facility.Id))) who = byId[id];
            }

            if (who is null) continue;

            Make(status, place, set, shape, who);
        }

        return made;

        void Make(AssignmentStatusConstants status, Placed place, RequirementSet set, SetSeed shape, Seeded who)
        {
            var (start, end, created) = status switch
            {
                AssignmentStatusConstants.Completed => Dates(day.AddDays(-(int)(110 + rng() * 220)), rng, 91, (int)(10 + rng() * 30), false),
                AssignmentStatusConstants.Active => Dates(day.AddDays(-(int)(7 + rng() * 63)), rng, rng() < 0.7 ? 91 : 182, (int)(10 + rng() * 30), false),
                _ => Dates(day.AddDays((int)(3 + rng() * 72)), rng, rng() < 0.7 ? 91 : 182, (int)(1 + rng() * 29), true),
            };

            var physician = shape.Profession == "Physician";
            var rate = physician ? 180 + Math.Round((decimal)rng() * 80, 0) : shape.Profession == "Registered Nurse" ? 55 + Math.Round((decimal)rng() * 45, 0) : 95 + Math.Round((decimal)rng() * 45, 0);

            var assignment = new Assignment
            {
                ClinicianId = who.Clinician.Id,
                FacilityId = place.Facility.Id,
                RequirementSetId = set.Id,
                Unit = set.Unit,
                StartDate = start,
                EndDate = end,
                Status = status,
                BillRateHourly = rate,
                HoursPerWeek = physician ? 40 : rng() < 0.7 ? 36 : 48,
            };
            Stamp(assignment, created);

            ApplyReadiness(context, assignment, set, place, credentialsByClinician[who.Clinician.Id], implemented, b.Now, rng);
            context.Assignment.Add(assignment);
            made.Add((assignment, place));
        }

        static (DateTime Start, DateTime End, DateTime Created) Dates(DateTime start, Func<double> rng, int length, int leadDays, bool upcoming) =>
            (start, start.AddDays(length), upcoming ? start.AddDays(-leadDays - 5) : start.AddDays(-leadDays));
    }

    /// <summary>Evaluates the set against the clinician's credentials with the API's own rule, and writes the gaps and the readiness history.</summary>
    private static void ApplyReadiness(
        DataContext context, Assignment assignment, RequirementSet set, Placed place, List<Credential> held,
        IReadOnlySet<string> implemented, DateTime now, Func<double> rng)
    {
        // An assignment that created in the future would break the history's order; the earliest it can have been made is a day ago.
        if (Made(assignment, now) > now) Stamp(assignment, now.AddDays(-1));

        var open = assignment.Status is AssignmentStatusConstants.Pending or AssignmentStatusConstants.Submitted
            or AssignmentStatusConstants.Confirmed or AssignmentStatusConstants.Active;

        if (assignment.Status == AssignmentStatusConstants.Cancelled)
        {
            assignment.ReadinessStatus = ReadinessStatusConstants.Unknown;
            assignment.ReadinessTimestamp = Made(assignment, now);
            return;
        }

        if (assignment.Status == AssignmentStatusConstants.Completed)
        {
            // Finished: it was ready before it started.
            var cleared = Made(assignment, now).AddDays(1 + (int)(rng() * 14));
            if (cleared > assignment.StartDate) cleared = assignment.StartDate.AddDays(-1);
            AddReadinessHistory(context, assignment, ReadinessStatusConstants.Ready, cleared, "Everything was on file and checked.");
            return;
        }

        var facts = held.Select(x => new CredentialFacts(x.Id, x.Type, x.SubType, x.IssuingState, x.Status, x.ExpiryDate, x.Number, x.IsMultistate, x.Result == HealthResultConstants.DeclinedWithExemption)).ToList();
        var items = set.RequirementItemList.OrderBy(x => x.SortOrder)
            .Select(x => new ItemFacts(x.Id, x.CredentialType, x.SubType, x.MustBeVerified, x.MustBeValidThroughAssignmentEnd, x.AcceptsCompactLicense, x.IsOptional, x.AcceptsDeclination))
            .ToList();
        var results = AssignmentRules.Evaluate(items, facts, place.Facility.State, assignment.EndDate, CompactRules.Matcher(implemented, place.Facility.State));
        var readiness = AssignmentRules.Readiness(results, assignment.StartDate, now);
        var gaps = results.Where(x => x.Gap is not null && !x.Item.IsOptional).ToList();

        foreach (var g in gaps)
            assignment.AssignmentGapList.Add(new AssignmentGap { AssignmentId = assignment.Id, RequirementItemId = g.Item.Id, Kind = g.Gap!.Value, CredentialId = g.Match?.Id, LapsesOn = g.LapsesOn });

        var summary = gaps.Count == 0 ? "Everything is on file and checked." : $"{gaps.Count} {(gaps.Count == 1 ? "item" : "items")} to complete.";
        if (readiness == ReadinessStatusConstants.Ready)
        {
            var cleared = Made(assignment, now).AddDays(1 + (int)(rng() * 18));
            if (cleared > now) cleared = now.AddHours(-2);
            AddReadinessHistory(context, assignment, readiness, cleared, summary);
        }
        else
        {
            context.AssignmentReadinessEvent.Add(new AssignmentReadinessEvent
            {
                AssignmentId = assignment.Id, FromReadiness = ReadinessStatusConstants.Unknown, ToReadiness = readiness,
                GapSummary = summary, OccurredTimestamp = Made(assignment, now),
            });
            assignment.ReadinessStatus = readiness;
            assignment.ReadinessTimestamp = Made(assignment, now);
        }

        _ = open;
    }

    /// <summary>The usual path to Ready: not ready when made, ready a few days later.</summary>
    private static void AddReadinessHistory(DataContext context, Assignment assignment, ReadinessStatusConstants final, DateTime cleared, string summary)
    {
        context.AssignmentReadinessEvent.Add(new AssignmentReadinessEvent
        {
            AssignmentId = assignment.Id, FromReadiness = ReadinessStatusConstants.Unknown, ToReadiness = ReadinessStatusConstants.NotReady,
            GapSummary = "Items were missing when the assignment was made.", OccurredTimestamp = Made(assignment, cleared),
        });
        context.AssignmentReadinessEvent.Add(new AssignmentReadinessEvent
        {
            AssignmentId = assignment.Id, FromReadiness = ReadinessStatusConstants.NotReady, ToReadiness = final,
            GapSummary = summary, OccurredTimestamp = cleared,
        });
        assignment.ReadinessStatus = final;
        assignment.ReadinessTimestamp = cleared;
        assignment.ClearedTimestamp = cleared;
    }

    // ------------------------------------------------------------------------------------------------ screening and checklists

    private const string FcraConsent = "I authorize Credential Vault and its screening vendor to obtain a consumer report about me for credentialing, and I have received the disclosure.";

    private static string Sha(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static void AddScreeningAndChecklists(DataContext context, Base b, List<Credential> all, Guid credentialerId, Func<double> rng)
    {
        var nurses = b.Clinicians.Where(x => x.IsNurse).ToList();
        var chosen = nurses.OrderBy(_ => rng()).Take(32).ToList();
        var consider = chosen[6]; // an even slot (a background check) that is far enough along to be complete

        for (var i = 0; i < chosen.Count; i++)
        {
            var c = chosen[i];
            var kind = i % 2 == 0 ? ScreeningKindConstants.BackgroundCheck : ScreeningKindConstants.DrugScreen;
            var status = i < 3 ? ScreeningStatusConstants.InProgress : i < 5 ? ScreeningStatusConstants.Invited : ScreeningStatusConstants.Complete;
            var ordered = b.Now.AddDays(-(int)(3 + rng() * 150));
            if (status != ScreeningStatusConstants.Complete) ordered = b.Now.AddDays(-(int)(1 + rng() * 3));

            var signature = new Signature
            {
                ClinicianId = c.Clinician.Id,
                SignerUserId = c.Clinician.Id,
                SignerIsStaff = false,
                EntityType = "FcraDisclosure",
                EntityId = c.Clinician.Id,
                Version = 1,
                TypedName = $"{c.Clinician.FirstName} {c.Clinician.LastName}",
                ConsentText = FcraConsent,
                ContentSha256 = Sha(FcraConsent),
                SignedTimestamp = ordered.AddMinutes(-20),
                IpAddress = "203.0.113.10",
                UserAgent = "Demonstration data",
            };
            context.Signature.Add(signature);

            var outcome = status == ScreeningStatusConstants.Complete
                ? (c == consider && kind == ScreeningKindConstants.BackgroundCheck ? HealthResultConstants.Consider
                    : kind == ScreeningKindConstants.DrugScreen ? HealthResultConstants.Negative : HealthResultConstants.Clear)
                : HealthResultConstants.Unknown;

            var order = new ScreeningOrder
            {
                ClinicianId = c.Clinician.Id,
                Kind = kind,
                Vendor = "Demonstration vendor",
                VendorReference = $"DEMO-{1000 + i}",
                Package = kind == ScreeningKindConstants.DrugScreen ? "10-panel" : "Standard",
                Status = status,
                Outcome = outcome,
                OrderedByUserId = credentialerId,
                OrderedTimestamp = ordered,
                CompletedTimestamp = status == ScreeningStatusConstants.Complete ? ordered.AddDays(2) : null,
                AuthorizationConfirmedTimestamp = signature.SignedTimestamp,
                SignatureId = signature.Id,
            };

            if (status == ScreeningStatusConstants.Complete)
            {
                var credential = new Credential
                {
                    ClinicianId = c.Clinician.Id,
                    Type = kind == ScreeningKindConstants.DrugScreen ? CredentialTypeConstants.DrugScreen : CredentialTypeConstants.BackgroundCheck,
                    Result = outcome,
                    ResultDate = order.CompletedTimestamp,
                    IssueDate = order.CompletedTimestamp,
                    IssuingBody = "Demonstration vendor",
                };
                Stamp(credential, order.CompletedTimestamp!.Value);
                var flagged = outcome == HealthResultConstants.Consider;
                context.Verification.Add(new Verification
                {
                    Credential = credential,
                    Source = VerificationSourceConstants.Manual,
                    Status = flagged ? VerificationStatusConstants.Discrepancy : VerificationStatusConstants.Verified,
                    CheckedTimestamp = order.CompletedTimestamp.Value,
                    CheckedByUserId = credentialerId,
                    Notes = flagged ? "The vendor asks the employer to consider the findings. A person decides." : "Screening complete.",
                });
                credential.Status = flagged ? CredentialStatusConstants.Flagged : CredentialStatusConstants.Verified;
                credential.StatusTimestamp = order.CompletedTimestamp.Value;
                context.Credential.Add(credential);
                order.CredentialId = credential.Id;
                order.Note = flagged ? "Consider: findings for a person to review. Nothing is rejected automatically." : null;

                if (flagged)
                {
                    context.Alert.Add(new Alert
                    {
                        ClinicianId = c.Clinician.Id,
                        CredentialId = credential.Id,
                        Type = AlertTypeConstants.ScreeningAdverse,
                        Message = $"{c.Clinician.FirstName} {c.Clinician.LastName}: background check needs a person to review the findings.",
                        DedupeKey = $"screening-adverse:{order.VendorReference}",
                        RaisedTimestamp = order.CompletedTimestamp.Value,
                    });
                }
            }

            context.ScreeningOrder.Add(order);
        }

        AddChecklists(context, b, credentialerId, rng);
    }

    private static void AddChecklists(DataContext context, Base b, Guid credentialerId, Func<double> rng)
    {
        var templates = context.ChecklistTemplate.AsNoTracking().Where(x => x.IsActive).ToList();
        if (templates.Count == 0) return;

        var people = b.Clinicians.Where(x => x.IsNurse).OrderBy(_ => rng()).Take(40).ToList();
        for (var i = 0; i < people.Count; i++)
        {
            var c = people[i];
            var template = templates.FirstOrDefault(x => x.Profession == c.Clinician.Profession) ?? templates[0];
            var status = i < 8 ? ChecklistStatusConstants.Sent : i < 14 ? ChecklistStatusConstants.InProgress : i < 22 ? ChecklistStatusConstants.Submitted : ChecklistStatusConstants.Reviewed;
            var assigned = b.Now.AddDays(-(int)(4 + rng() * 120));

            var row = new ChecklistAssignment
            {
                ClinicianId = c.Clinician.Id,
                ChecklistTemplateId = template.Id,
                Status = status,
                AssignedByUserId = credentialerId,
                AssignedTimestamp = assigned,
            };

            if (status != ChecklistStatusConstants.Sent)
            {
                row.Answers = new ChecklistAnswers();
                foreach (var item in (template.Content?.Sections ?? []).SelectMany(s => s.Items))
                    row.Answers.Items[item.Key] = new ChecklistAnswer { Rating = 2 + (int)(rng() * 4), Frequency = rng() < 0.5 ? "Weekly" : "Monthly" };
            }

            if (status is ChecklistStatusConstants.Submitted or ChecklistStatusConstants.Reviewed)
            {
                var submitted = assigned.AddDays(1 + (int)(rng() * 5));
                if (submitted > b.Now) submitted = b.Now.AddHours(-1);
                var text = "I confirm these ratings are accurate and I understand they are part of my credentialing file.";
                var signature = new Signature
                {
                    ClinicianId = c.Clinician.Id, SignerUserId = c.Clinician.Id, SignerIsStaff = false, EntityType = "ChecklistAssignment", EntityId = row.Id,
                    Version = template.Version, TypedName = $"{c.Clinician.FirstName} {c.Clinician.LastName}", ConsentText = text, ContentSha256 = Sha(text),
                    SignedTimestamp = submitted, IpAddress = "203.0.113.11", UserAgent = "Demonstration data",
                };
                context.Signature.Add(signature);
                row.SignatureId = signature.Id;
                row.SubmittedTimestamp = submitted;

                if (status == ChecklistStatusConstants.Reviewed)
                {
                    var reviewed = submitted.AddDays(1);
                    if (reviewed > b.Now) reviewed = b.Now.AddMinutes(-30);
                    var credential = new Credential
                    {
                        ClinicianId = c.Clinician.Id, Type = CredentialTypeConstants.SkillsChecklist, SubType = template.Name, IssueDate = reviewed,
                        ExpiryDate = reviewed.AddYears(1), IssuingBody = "Credential Vault",
                    };
                    Stamp(credential, reviewed);
                    context.Verification.Add(new Verification
                    {
                        Credential = credential, Source = VerificationSourceConstants.Manual, Status = VerificationStatusConstants.Verified,
                        CheckedTimestamp = reviewed, CheckedByUserId = credentialerId, Notes = "Reviewed against the signed checklist.",
                    });
                    credential.Status = CredentialStatusConstants.Verified;
                    credential.StatusTimestamp = reviewed;
                    context.Credential.Add(credential);
                    row.ReviewedByUserId = credentialerId;
                    row.ReviewedTimestamp = reviewed;
                    row.CredentialId = credential.Id;
                }
            }

            context.ChecklistAssignment.Add(row);
        }
    }

    // ------------------------------------------------------------------------------------------------ messages

    private static void AddMessages(DataContext context, Base b, Func<double> rng, MockDataResult result)
    {
        // Text goes only to people who opted in; email to everyone.
        var contacts = new Dictionary<Guid, bool>();
        foreach (var c in b.Clinicians)
        {
            if (rng() > 0.6) continue;
            var sms = rng() < 0.55;
            contacts[c.Clinician.Id] = sms;
            context.ContactPreference.Add(new ContactPreference
            {
                ClinicianId = c.Clinician.Id,
                EmailOptIn = true,
                SmsOptIn = sms,
                SmsOptInTimestamp = sms ? b.Now.AddDays(-(int)(10 + rng() * 200)) : null,
                SmsOptInSource = sms ? "Clinician page" : null,
                SmsConsentText = sms ? "I agree to receive text messages about my credentials. Message and data rates may apply. Reply STOP to opt out." : null,
            });
        }

        var kinds = new (MessageKindConstants Kind, string Key, string Subject, string Body)[]
        {
            (MessageKindConstants.RenewalReminder, MessageTemplateDefaults.RenewalReminder, "A credential of yours expires soon", "One of your credentials expires within 30 days. Please upload the renewed copy."),
            (MessageKindConstants.MissingItemsRequest, MessageTemplateDefaults.MissingItems, "Items we still need for your assignment", "We still need a few items before your assignment can start. Sign in to see what is missing."),
            (MessageKindConstants.ChecklistRequest, MessageTemplateDefaults.ChecklistRequest, "Your skills checklist is ready", "Please complete and sign your skills checklist."),
            (MessageKindConstants.ScreeningInvite, MessageTemplateDefaults.ScreeningInvite, "Your screening invitation", "Your screening vendor has sent you an invitation. Please complete it within 3 days."),
        };

        var written = 0;
        var people = b.Clinicians.OrderBy(_ => rng()).Take(150).ToList();
        var bounce = 0;
        foreach (var c in people)
        {
            var count = 1 + (int)(rng() * 3);
            for (var m = 0; m < count; m++)
            {
                var k = kinds[(int)(rng() * kinds.Length)];
                var sms = contacts.TryGetValue(c.Clinician.Id, out var optedIn) && optedIn && rng() < 0.5;
                var queued = b.Now.AddDays(-(int)(rng() * 60)).AddMinutes(-(int)(rng() * 600));
                var roll = rng();
                var status = written < 2 ? MessageStatusConstants.Bounced
                    : roll < 0.04 ? MessageStatusConstants.Sent
                    : roll < 0.07 ? MessageStatusConstants.Failed
                    : roll < 0.08 ? MessageStatusConstants.Queued
                    : MessageStatusConstants.Delivered;
                if (status == MessageStatusConstants.Bounced) { sms = false; bounce++; }
                if (status == MessageStatusConstants.Queued) queued = b.Now.AddMinutes(-2);

                var sent = status == MessageStatusConstants.Queued ? (DateTime?)null : queued.AddMinutes(1);
                context.Message.Add(new Message
                {
                    Channel = sms ? MessageChannelConstants.Sms : MessageChannelConstants.Email,
                    Kind = k.Kind,
                    ClinicianId = c.Clinician.Id,
                    ToAddress = sms ? c.Clinician.Phone ?? "555-0100" : c.Clinician.Email,
                    Subject = sms ? null : k.Subject,
                    Body = k.Body,
                    TemplateKey = k.Key,
                    Status = status,
                    ProviderMessageId = sent is null ? null : $"demo-{written:D5}",
                    QueuedTimestamp = queued,
                    SendAfterTimestamp = queued,
                    SentTimestamp = sent,
                    DeliveredTimestamp = status == MessageStatusConstants.Delivered ? queued.AddMinutes(2 + (int)(rng() * 3)) : null,
                    Error = status switch { MessageStatusConstants.Bounced => "The mailbox does not exist.", MessageStatusConstants.Failed => "The provider could not deliver it.", _ => null },
                    AttemptCount = status == MessageStatusConstants.Queued ? 0 : 1,
                    Segments = sms ? 1 : 0,
                    DedupeKey = $"seed:{written:D5}",
                });
                written++;
            }
        }

        result.Messages = written;
    }

    // ------------------------------------------------------------------------------------------------ VMS and integrations

    private static void AddVmsSubmissions(DataContext context, List<(Assignment Assignment, Placed Place)> assignments, List<Placed> places, Guid credentialerId, DateTime now, Func<double> rng)
    {
        var eligible = assignments
            .Where(x => x.Place.Seed.Vms == VmsKindConstants.Generic
                        && x.Assignment.ReadinessStatus == ReadinessStatusConstants.Ready
                        && x.Assignment.Status is AssignmentStatusConstants.Confirmed or AssignmentStatusConstants.Active or AssignmentStatusConstants.Submitted or AssignmentStatusConstants.Pending)
            .ToList();

        var i = 0;
        foreach (var (assignment, place) in eligible)
        {
            var lakeview = place.Seed.Code == LakeviewVmsCode;
            var status = lakeview ? VmsStatusConstants.NeedsInfo : i % 7 == 0 ? VmsStatusConstants.Submitted : VmsStatusConstants.Accepted;
            var sent = now.AddDays(-(int)(1 + rng() * 14)).AddMinutes(-(int)(rng() * 400));
            var history = new List<VmsHistoryEntry> { new() { Status = VmsStatusConstants.Submitted, At = sent } };
            string? note = null;
            if (status != VmsStatusConstants.Submitted)
            {
                note = lakeview ? SimulatedVmsConnector.NeedsInfoNote : null;
                history.Add(new VmsHistoryEntry { Status = status, At = sent.AddSeconds(30), Note = note });
            }

            context.VmsSubmission.Add(new VmsSubmission
            {
                AssignmentId = assignment.Id,
                ClinicianId = assignment.ClinicianId,
                Kind = VmsKindConstants.Generic,
                FacilityCode = place.Seed.Code,
                Reference = $"SIM-VMS-{4000 + i}",
                Status = status,
                Note = note,
                SubmittedByUserId = credentialerId,
                SubmittedTimestamp = sent,
                LastCheckedTimestamp = history[^1].At,
                History = history,
            });
            i++;
        }
    }

    private static void AddIntegrationActivity(DataContext context, Base b, Func<double> rng)
    {
        var people = b.Clinicians.OrderBy(_ => rng()).Take(60).ToList();
        string[] words = ["Verified", "Verified", "Verified", "Expiring", "Incomplete", "Blocked"];
        var failed = 0;
        for (var d = 14; d >= 0; d--)
        {
            var at = b.Now.AddDays(-d).Date.AddHours(6);
            var pushed = 0;
            foreach (var c in people.Where(_ => rng() < (d == 14 ? 1.0 : 0.08)))
            {
                var fail = failed < 3 && d is 9 or 4 or 1 && pushed == 0;
                if (fail) failed++;
                context.IntegrationEvent.Add(new IntegrationEvent
                {
                    Service = "HireHub", Kind = "StandingPush", ClinicianId = c.Clinician.Id,
                    Outcome = fail ? IntegrationOutcomeConstants.Failed : IntegrationOutcomeConstants.Succeeded,
                    Detail = words[(int)(rng() * words.Length)],
                    Message = fail ? "HireHub did not answer (503)." : d == 14 ? "Created" : "Updated",
                    OccurredTimestamp = at.AddMinutes(pushed),
                });
                pushed++;
            }

            if (d % 1 == 0)
                context.IntegrationEvent.Add(new IntegrationEvent
                {
                    Service = "HireHub", Kind = "StandingSweepFull", Outcome = IntegrationOutcomeConstants.Succeeded,
                    Message = $"{pushed} pushed, 0 failed", OccurredTimestamp = at.AddHours(1),
                });

            for (var r = 0; r < 1 + (int)(rng() * 4); r++)
                context.IntegrationEvent.Add(new IntegrationEvent
                {
                    Service = "JobBoard", Kind = r % 3 == 0 ? "BadgeRead" : "StandingRead",
                    Outcome = IntegrationOutcomeConstants.Succeeded, OccurredTimestamp = at.AddHours(8 + r),
                });
        }

        // A partner key whose full text is not stored anywhere; only its hash, as the real ones.
        const string demoKey = "cvk_demo0000000000000000000000000000000000";
        context.PartnerApiKey.Add(new PartnerApiKey
        {
            Name = "Partner job board (demonstration)",
            KeyPrefix = demoKey[..12],
            KeyHash = Sha(demoKey).ToUpperInvariant().ToLowerInvariant(),
            LastUsedTimestamp = b.Now.AddHours(-3),
        });
    }

    // ------------------------------------------------------------------------------------------------ 26 weeks of snapshots

    /// <summary>One weekly reading per metric and scope, each easing from an older, slower figure to a newer, better one. Invented.</summary>
    private static void AddSnapshots(DataContext context, List<Brand> brands, DateTime day, Func<double> rng, MockDataResult result)
    {
        var track = new Dictionary<string, (decimal From, decimal To, bool Scales)>
        {
            [InsightKeys.ReadinessRate] = (61, 82, false),
            [InsightKeys.CliniciansClearedRate] = (48, 71, false),
            [InsightKeys.TimeToClearMedian] = (11.5m, 6.2m, false),
            [InsightKeys.TimeToClearP90] = (24, 13, false),
            [InsightKeys.TimeToReadyMedian] = (9, 4.5m, false),
            [InsightKeys.RevenueAtRisk] = (190000, 120000, true),
            [InsightKeys.RevenueProtected] = (310000, 470000, true),
            [InsightKeys.QueuePending] = (96, 38, true),
            [InsightKeys.QueueAgeMedian] = (52, 19, false),
            [InsightKeys.QueueAgeP90] = (160, 70, false),
            [InsightKeys.ThroughputPerCredentialer] = (38, 61, false),
            [InsightKeys.AutomationRate] = (31, 58, false),
            [InsightKeys.PacketsSent] = (30, 55, true),
            [InsightKeys.PacketsOpenedRate] = (66, 84, false),
            [InsightKeys.PacketsTimeToFirstOpen] = (20, 8, false),
            [InsightKeys.AlertsOpen] = (120, 64, true),
            [InsightKeys.AlertsTimeToAck] = (30, 11, false),
            [InsightKeys.MessagesDeliveredRate] = (90, 97, false),
            [InsightKeys.ExclusionHitsOpen] = (3, 3, true),
        };

        var scopes = new List<Guid?> { null };
        scopes.AddRange(brands.Select(x => (Guid?)x.Id));
        var written = 0;
        foreach (var brandId in scopes)
        {
            for (var weeksAgo = SnapshotWeeks; weeksAgo >= 1; weeksAgo--)
            {
                var t = (decimal)(SnapshotWeeks - weeksAgo) / (SnapshotWeeks - 1);
                foreach (var (key, (from, to, scales)) in track)
                {
                    var noise = 1 + ((decimal)rng() - 0.5m) * 0.06m;
                    var share = brandId is null || !scales ? 1m : 1m / brands.Count * (0.8m + (decimal)rng() * 0.4m);
                    var value = (from + (to - from) * t) * noise * share;
                    if (key is InsightKeys.ReadinessRate or InsightKeys.CliniciansClearedRate or InsightKeys.PacketsOpenedRate or InsightKeys.AutomationRate or InsightKeys.MessagesDeliveredRate)
                        value = Math.Min(100m, value);
                    context.MetricSnapshot.Add(new MetricSnapshot
                    {
                        SnapshotDate = day.AddDays(-7 * weeksAgo), MetricKey = key, BrandId = brandId,
                        Value = key.StartsWith("revenue", StringComparison.Ordinal) ? Math.Round(value, 0) : Math.Round(value, 1),
                    });
                    written++;
                }
            }
        }

        result.Snapshots = written;
    }
}
