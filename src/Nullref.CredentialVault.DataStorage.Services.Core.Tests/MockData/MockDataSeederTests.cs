using Nullref.CredentialVault.DataStorage.Services.Core.RecurringJobs;
using Nullref.CredentialVault.MockData;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.MockData;

/// <summary>
/// Pins the shape of the demo dataset (the sizes the plan promises, the rules a packet and an exclusion hit must follow) so a
/// change to the seeder that quietly breaks the demo fails here. One seeded database is shared by the whole class.
/// </summary>
/// <remarks>Unverified: not compiled or run (no .NET SDK was available when written). InMemory does not prove Npgsql behaviour.</remarks>
public class MockDataSeederTests : IDisposable
{
    private static readonly DateTime Today = new(2026, 10, 24, 0, 0, 0, DateTimeKind.Utc);

    private readonly DataContext _context;
    private readonly MockDataSeeder.MockDataResult _result;

    public MockDataSeederTests()
    {
        _context = NewContext();
        foreach (var template in Nullref.CredentialVault.Infrastructure.ChecklistTemplateDefaults.All)
            _context.ChecklistTemplate.Add(DataStorage.Entity.ChecklistTemplate.From(template));
        _context.SaveChanges();
        _result = MockDataSeeder.Seed(_context, purgeData: true, today: Today);
    }

    private static DataContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var context = new DataContext(new ContextStartup("test-user"), options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void ItSeedsTheSizesThePlanPromises()
    {
        Assert.Equal(5, _context.Brand.Count());
        Assert.Equal(MockDataSeeder.ClinicianCount, _context.Clinician.Count());
        Assert.Equal(5, _context.StaffUser.Count());
        Assert.InRange(_context.Credential.Count(), 1200, 1800);
        Assert.Equal(_context.Credential.Count(), _result.Credentials);
    }

    [Fact]
    public void EveryBrandHasClinicians()
        => Assert.All(_context.Brand.Select(b => _context.Clinician.Count(c => c.BrandId == b.Id)).ToList(), n => Assert.True(n > 0));

    [Fact]
    public void EveryNpi_IsValid_Unique_AndCannotBeARealOne()
    {
        var npis = _context.Clinician.Where(c => c.Npi != null).Select(c => c.Npi!).ToList();

        Assert.Equal(MockDataSeeder.ClinicianCount - MockDataSeeder.ManualReviewClinicians, npis.Count);
        Assert.Equal(npis.Count, npis.Distinct().Count());
        Assert.All(npis, npi =>
        {
            Assert.True(NpiNumber.IsValid(npi), npi);
            Assert.StartsWith("9", npi); // real NPIs start with 1 or 2
        });
    }

    [Fact]
    public void AFewDozenCredentials_ExpireWithin30Days_AndAreStillValid()
    {
        var soon = _context.Credential
            .Where(c => c.ExpiryDate != null && c.ExpiryDate >= Today && c.ExpiryDate <= Today.AddDays(30))
            .ToList();

        Assert.InRange(soon.Count, MockDataSeeder.ExpiringWithin30Days, 80);
        Assert.Contains(soon, c => c.Status == CredentialStatusConstants.Expiring);
    }

    [Fact]
    public void SomeCredentials_AreExpired_AndOthersAwaitVerification()
    {
        Assert.True(_context.Credential.Any(c => c.Status == CredentialStatusConstants.Expired));
        Assert.True(_context.Credential.Any(c => c.Status == CredentialStatusConstants.Unverified));
        Assert.True(_context.Credential.Any(c => c.Status == CredentialStatusConstants.Flagged));
        Assert.True(_context.Credential.Any(c => c.Status == CredentialStatusConstants.Verified));
    }

    [Fact]
    public void ThreeClinicians_AreConfirmedOnAnExclusionList()
    {
        var listed = _context.ExclusionCheck.Where(x => x.Outcome == ExclusionOutcomeConstants.Listed).Select(x => x.ClinicianId).Distinct().ToList();

        Assert.Equal(MockDataSeeder.ExclusionHitClinicians, listed.Count);
        Assert.Equal(MockDataSeeder.ExclusionHitClinicians, _context.Alert.Count(a => a.Type == AlertTypeConstants.ExclusionHit));
    }

    [Fact]
    public void FiveClinicians_AreWaitingOnAManualExclusionReview_BecauseTheyHaveNoNpi()
    {
        var manual = _context.ExclusionCheck.Where(x => x.Outcome == ExclusionOutcomeConstants.ManualReviewNeeded).Select(x => x.ClinicianId).Distinct().ToList();

        Assert.Equal(MockDataSeeder.ManualReviewClinicians, manual.Count);
        Assert.All(manual, id => Assert.Null(_context.Clinician.Single(c => c.Id == id).Npi));
    }

    [Fact]
    public void EveryClinicianHasAnExclusionCheckOnFile()
        => Assert.Equal(MockDataSeeder.ClinicianCount, _context.ExclusionCheck.Select(x => x.ClinicianId).Distinct().Count());

    [Fact]
    public void ThereAreReadyMadePackets_WithOnlyVerifiedOrExpiringCredentials_OfTheirOwnClinician()
    {
        Assert.True(_context.Packet.Count() >= 5);

        foreach (var packet in _context.Packet.ToList())
        {
            var credentials = _context.PacketItem.Where(i => i.PacketId == packet.Id).Select(i => i.Credential).ToList();
            Assert.NotEmpty(credentials);
            Assert.All(credentials, c =>
            {
                Assert.Equal(packet.ClinicianId, c.ClinicianId);
                Assert.True(c.Status is CredentialStatusConstants.Verified or CredentialStatusConstants.Expiring, $"{c.Id} is {c.Status}");
            });
        }
    }

    [Fact]
    public void ThePacketsIncludeOpenOnesAndOneRevokedAndOneExpired()
    {
        Assert.Contains(_context.Packet.ToList(), p => p.RevokedTimestamp is null && p.ExpiresTimestamp > Today);
        Assert.Contains(_context.Packet.ToList(), p => p.RevokedTimestamp is not null);
        Assert.Contains(_context.Packet.ToList(), p => p.ExpiresTimestamp < Today);
    }

    [Fact]
    public void LinksAreStoredHashedOnly_AndTheHarnessIsToldTheRawToken()
    {
        var packetLinks = _result.Links.Where(l => l.Path.StartsWith("/p/")).ToList();
        Assert.NotEmpty(packetLinks);

        foreach (var link in packetLinks)
        {
            var token = link.Path["/p/".Length..];
            Assert.True(_context.Packet.Any(p => p.TokenHash == SecureToken.Hash(token)), link.Description);
            Assert.False(_context.Packet.Any(p => p.TokenHash == token), "a raw token must never be stored");
        }

        Assert.Contains(_result.Links, l => l.Path.StartsWith("/r/"));
    }

    [Fact]
    public void ReferenceRequests_ExistInEveryStatusShape()
    {
        var statuses = _context.ReferenceRequest.Select(r => r.Status).Distinct().ToList();
        Assert.Contains(ReferenceStatusConstants.Requested, statuses);
        Assert.Contains(ReferenceStatusConstants.Received, statuses);
        Assert.Contains(ReferenceStatusConstants.Verified, statuses);
    }

    [Fact]
    public void ExpiryAlerts_UseTheSameDedupeKeyAsTheSweep_SoRunningTheSweepDoesNotDuplicateThem()
    {
        var alert = _context.Alert.First(a => a.Type == AlertTypeConstants.Expiring30Days && a.CredentialId != null);
        var credential = _context.Credential.Single(c => c.Id == alert.CredentialId);

        var sweep = MonitoringSweeps.AlertFor(credential.ExpiryDate!.Value, Today, credential.Id);

        Assert.NotNull(sweep);
        Assert.Equal(sweep!.Value.Key, alert.DedupeKey);
    }

    [Fact]
    public void ReseedingGivesTheSameLinksAndPeople()
    {
        using var other = NewContext();
        var again = MockDataSeeder.Seed(other, purgeData: true, today: Today);

        Assert.Equal(_result.Links.Select(l => l.Path), again.Links.Select(l => l.Path));
        Assert.Equal(
            _context.Clinician.OrderBy(c => c.Email).Select(c => c.Npi + c.LastName).ToList(),
            other.Clinician.OrderBy(c => c.Email).Select(c => c.Npi + c.LastName).ToList());
    }

    [Fact]
    public void SeedingAPopulatedDatabaseWithoutAPurge_WritesNothing()
    {
        var before = _context.Clinician.Count();

        var second = MockDataSeeder.Seed(_context, purgeData: false, today: Today);

        Assert.True(second.Skipped);
        Assert.Equal(before, _context.Clinician.Count());
    }

    [Fact]
    public void SeedingAgainWithAPurge_ReplacesRatherThanDoubles()
    {
        MockDataSeeder.Seed(_context, purgeData: true, today: Today);

        Assert.Equal(MockDataSeeder.ClinicianCount, _context.Clinician.Count());
        Assert.Equal(5, _context.Brand.Count());
    }

    [Fact]
    public void EveryLoginSharesAPasswordThatMeetsThePolicy()
    {
        Assert.True(PasswordPolicy.IsValid(MockDataSeeder.MockPassword));
        var clinician = _context.Clinician.First();
        Assert.True(PasswordHasher.Verify(MockDataSeeder.MockPassword, clinician.PasswordHash!));
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    // ---- the expansion (plan step K1)

    [Fact]
    public void ItSeedsFacilitiesAndAssignments_WithReadinessFromTheRealRule()
    {
        Assert.Equal(12, _context.Facility.Count());
        Assert.Equal(5, _context.Facility.Select(x => x.State).Distinct().Count());
        Assert.All(_context.Facility.Select(f => _context.RequirementSet.Count(s => s.FacilityId == f.Id)).ToList(), n => Assert.InRange(n, 2, 4));
        Assert.InRange(_context.Assignment.Count(), 140, 160);
        Assert.Equal(_context.Assignment.Count(), _result.Assignments);

        var open = _context.Assignment.Where(x => x.Status == AssignmentStatusConstants.Pending || x.Status == AssignmentStatusConstants.Submitted
            || x.Status == AssignmentStatusConstants.Confirmed || x.Status == AssignmentStatusConstants.Active).ToList();
        Assert.Contains(open, x => x.ReadinessStatus == ReadinessStatusConstants.Ready);
        Assert.Contains(open, x => x.ReadinessStatus == ReadinessStatusConstants.NotReady);
        Assert.Contains(open, x => x.ReadinessStatus == ReadinessStatusConstants.AtRisk);
        // A gap row exists exactly for the open assignments that are not ready.
        var withGaps = _context.AssignmentGap.Select(g => g.AssignmentId).Distinct().ToHashSet();
        Assert.All(open, x => Assert.Equal(x.ReadinessStatus != ReadinessStatusConstants.Ready, withGaps.Contains(x.Id)));
    }

    [Fact]
    public void TheDemoClinicians_AlwaysHaveAssignments_IncludingOneRunningNow()
    {
        for (var i = 1; i <= MockDataSeeder.DemoClinicianCount; i++)
        {
            var email = MockDataSeeder.ClinicianEmail(i);
            var mine = _context.Assignment.Where(x => x.Clinician.Email == email).ToList();
            Assert.NotEmpty(mine);
            Assert.Contains(mine, x => x.Status == AssignmentStatusConstants.Active);
        }
    }

    [Fact]
    public void BillRates_FollowThePlan()
    {
        var rows = _context.Assignment.Where(x => x.BillRateHourly != null).Select(x => new { x.BillRateHourly, x.Clinician.Profession }).ToList();
        Assert.All(rows.Where(x => x.Profession == "Physician"), x => Assert.InRange(x.BillRateHourly!.Value, 180m, 260m));
        Assert.All(rows.Where(x => x.Profession != "Physician"), x => Assert.InRange(x.BillRateHourly!.Value, 55m, 140m));
    }

    [Fact]
    public void EverySeededClinician_IsADemoClinician_AndTheExecutiveSeatExists()
    {
        Assert.All(_context.Clinician, x => Assert.True(x.IsDemo));
        Assert.Contains(_context.StaffUser, x => x.Email == MockDataSeeder.ExecutiveEmail && x.Role == StaffRoleConstants.Executive);
    }

    [Fact]
    public void ItSeedsTwentySixWeeksOfSnapshots_ThatImprove()
    {
        var readiness = _context.MetricSnapshot.Where(x => x.BrandId == null && x.MetricKey == "readiness.rate").OrderBy(x => x.SnapshotDate).ToList();
        Assert.Equal(MockDataSeeder.SnapshotWeeks, readiness.Count);
        Assert.True(readiness[^1].Value > readiness[0].Value);
        var clear = _context.MetricSnapshot.Where(x => x.BrandId == null && x.MetricKey == "time_to_clear.median_days").OrderBy(x => x.SnapshotDate).ToList();
        Assert.True(clear[^1].Value < clear[0].Value);
        Assert.All(_context.MetricSnapshot, x => Assert.True(x.SnapshotDate < Today));
    }

    [Fact]
    public void ItSeedsMessages_IncludingTwoBounces_AndTextOnlyToThoseWhoOptedIn()
    {
        Assert.Equal(2, _context.Message.Count(x => x.Status == MessageStatusConstants.Bounced));
        Assert.Contains(_context.Message, x => x.Status == MessageStatusConstants.Delivered);
        var optedIn = _context.ContactPreference.Where(x => x.SmsOptIn).Select(x => x.ClinicianId).ToHashSet();
        Assert.All(_context.Message.Where(x => x.Channel == MessageChannelConstants.Sms), x => Assert.Contains(x.ClinicianId!.Value, optedIn));
    }

    [Fact]
    public void ItSeedsHealthScreeningAndChecklists_WithOneConsiderThatNothingRejects()
    {
        Assert.Contains(_context.Credential, x => x.Type == CredentialTypeConstants.TbTest && x.Result == HealthResultConstants.Negative);
        var considers = _context.ScreeningOrder.Where(x => x.Outcome == HealthResultConstants.Consider).ToList();
        Assert.Single(considers);
        Assert.Equal(1, _context.Alert.Count(x => x.Type == AlertTypeConstants.ScreeningAdverse));
        Assert.NotEqual(CredentialStatusConstants.Rejected, _context.Credential.Single(x => x.Id == considers[0].CredentialId).Status);
        // Every order carries the clinician's signed disclosure, dated before the order.
        Assert.All(_context.ScreeningOrder.ToList(), o => Assert.True(_context.Signature.Single(s => s.Id == o.SignatureId).SignedTimestamp <= o.OrderedTimestamp));
        Assert.Equal(ChecklistStatusConstants.Reviewed, _context.ChecklistAssignment.ToList().GroupBy(x => x.Status).OrderByDescending(g => g.Count()).First().Key);
        Assert.Contains(_context.ChecklistAssignment, x => x.Status == ChecklistStatusConstants.Sent);
        Assert.Contains(_context.ChecklistAssignment, x => x.Status == ChecklistStatusConstants.Submitted);
    }

    [Fact]
    public void ItSeedsVmsSubmissions_AndTheLakeviewFacilityNeedsInfo()
    {
        Assert.Contains(_context.Facility, x => x.Name == MockDataSeeder.LakeviewFacilityName && x.VmsFacilityCode == "VMS-LAKE-02");
        Assert.Contains(_context.VmsSubmission, x => x.Status == VmsStatusConstants.Accepted);
        Assert.All(_context.VmsSubmission.Where(x => x.FacilityCode == "VMS-LAKE-02"), x => Assert.Equal(VmsStatusConstants.NeedsInfo, x.Status));
    }

    [Fact]
    public void ItBackdatesTheRoster_SoTimeToClearAndTheAuditFileHaveHistory()
    {
        Assert.All(_context.Clinician, x => Assert.True(x.CreatedTimestamp < Today.AddDays(-15)));
        var cleared = _context.Clinician.Where(x => x.FirstClearedTimestamp != null).ToList();
        Assert.NotEmpty(cleared);
        Assert.All(cleared, x => Assert.True(x.FirstClearedTimestamp > x.CreatedTimestamp));
        Assert.True(_context.CredentialRevision.Count() >= _context.Credential.Count());
        Assert.True(_context.IntegrationEvent.Any(x => x.Service == "HireHub" && x.Outcome == IntegrationOutcomeConstants.Failed));
        Assert.Contains(_context.Credential, x => x.IsMultistate && x.CompactJurisdiction != null);
    }
}
