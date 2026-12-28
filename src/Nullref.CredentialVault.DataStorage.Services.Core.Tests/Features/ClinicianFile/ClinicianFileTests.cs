using NodaTime;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ClinicianFile.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.ClinicianFile;

public class ClinicianFileTests : TestBase
{
    public ClinicianFileTests(ITestOutputHelper output) : base(output)
    {
    }

    private CredentialService Credentials => new(serviceConfiguration, Status, Readiness, HealthAccess);

    private ClinicianFileService Files => new(serviceConfiguration, Exports);

    /// <summary>The query for that day. Moves the test clock forward when the day is after it, as the API only looks back.</summary>
    private ClinicianFileQueryModel At(DateTime day)
    {
        if (day.Date > Now.Date)
            Now = day.AddHours(12);
        return new() { ClinicianId = Clinician.Id, DaysAgo = (Now.Date - day.Date).Days };
    }

    private static DateTime Day(int month, int day) => new(2026, month, day, 0, 0, 0, DateTimeKind.Utc);

    private async Task<CredentialModel> AddLicense(LocalDate expiry)
        => await Credentials.Create(new CreateCredentialModel
        {
            ClinicianId = Clinician.Id,
            Type = CredentialTypeConstants.StateLicense,
            IssuingState = "TX",
            IssuingBody = "Texas Board",
            Number = "TX-100",
            ExpiryDate = expiry,
        });

    [Fact]
    public async Task EveryAddEditAndRemoval_WritesARevision_WithWhoAndWhen()
    {
        var license = await AddLicense(new LocalDate(2027, 1, 1));
        Now = Now.AddDays(30);
        await Credentials.Update(new UpdateCredentialModel
        {
            CredentialId = license.CredentialId, IssuingState = "TX", IssuingBody = "Texas Board", Number = "TX-100", ExpiryDate = new LocalDate(2028, 1, 1),
        });
        Now = Now.AddDays(30);
        await Credentials.Delete(license.CredentialId);

        var revisions = await context.CredentialRevision.AsNoTracking().OrderBy(x => x.RevisedTimestamp).ToListAsync();
        Assert.Equal([RevisionKindConstants.Created, RevisionKindConstants.Updated, RevisionKindConstants.Deleted], revisions.Select(x => x.Kind).ToArray());
        Assert.Equal(new DateTime(2028, 1, 1), revisions[1].ExpiryDate);
        Assert.All(revisions, x => Assert.Equal(Admin.DisplayName, x.ChangedByName));
    }

    [Fact]
    public async Task AnUnchangedSave_WritesNoRevision()
    {
        var license = await AddLicense(new LocalDate(2027, 1, 1));

        await Credentials.Update(new UpdateCredentialModel
        {
            CredentialId = license.CredentialId, IssuingState = "TX", IssuingBody = "Texas Board", Number = "TX-100", ExpiryDate = new LocalDate(2027, 1, 1),
        });

        Assert.Equal(1, context.CredentialRevision.Count());
    }

    [Fact]
    public async Task TheFile_ShowsACredentialAsItStoodOnEachDay()
    {
        var license = await AddLicense(new LocalDate(2027, 1, 1)); // 15 June
        AddVerification(license.CredentialId, VerificationStatusConstants.Verified, VerificationSourceConstants.NpiDataStateBoard, Now);
        await Status.Recompute(license.CredentialId);
        Now = Day(7, 15).AddHours(12);
        await Credentials.Update(new UpdateCredentialModel
        {
            CredentialId = license.CredentialId, IssuingState = "TX", IssuingBody = "Texas Board", Number = "TX-100", ExpiryDate = new LocalDate(2028, 1, 1),
        });
        Now = Day(8, 15).AddHours(12);
        await Credentials.Delete(license.CredentialId);

        var before = await Files.Get(At(Day(6, 1)));
        var june = await Files.Get(At(Day(6, 20)));
        var july = await Files.Get(At(Day(7, 20)));
        var removed = await Files.Get(At(Day(8, 20)));

        Assert.Empty(before.Credentials);
        var then = Assert.Single(june.Credentials);
        Assert.Equal(new LocalDate(2027, 1, 1), then.ExpiryDate);
        Assert.Equal(CredentialStatusConstants.Verified, then.Status);
        Assert.True(then.DetailsFromHistory);
        Assert.Single(then.Verifications);

        var later = Assert.Single(july.Credentials);
        Assert.Equal(new LocalDate(2028, 1, 1), later.ExpiryDate);
        // The edit wrote a Pending check, so after it the credential is unverified again.
        Assert.Equal(CredentialStatusConstants.Unverified, later.Status);
        Assert.Equal(2, later.Verifications.Count);

        Assert.Empty(removed.Credentials);
    }

    [Fact]
    public async Task AStatusIsWorkedOutForTheDay_SoALicenseThatLapsedLaterWasStillCurrent()
    {
        var license = await AddLicense(new LocalDate(2026, 7, 1));
        AddVerification(license.CredentialId, VerificationStatusConstants.Verified);

        var inJune = await Files.Get(At(Day(6, 20)));
        var inAugust = await Files.Get(At(Day(8, 20)));

        Assert.Equal(CredentialStatusConstants.Expiring, inJune.Credentials.Single().Status);
        Assert.Equal(CredentialStatusConstants.Expired, inAugust.Credentials.Single().Status);
    }

    [Fact]
    public async Task ACredentialWithNoRevisions_PredatesTracking_AndShowsTodaysDetailsFromItsCreation()
    {
        var old = AddCredential(Clinician.Id, expiry: new DateTime(2031, 5, 5, 0, 0, 0, DateTimeKind.Utc));

        // Created on the real clock, so look from well after it.
        Now = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var file = await Files.Get(At(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)));

        var row = Assert.Single(file.Credentials);
        Assert.Equal(old.Id, row.CredentialId);
        Assert.False(row.DetailsFromHistory);
        Assert.Empty((await Files.Get(At(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)))).Credentials);
    }

    [Fact]
    public async Task ChecksAfterTheDay_AreLeftOut_AndExclusionsAndReferencesAreAsOfThatDay()
    {
        var license = AddCredential(Clinician.Id, expiry: new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        context.CredentialRevision.Add(new DbEntity.CredentialRevision { CredentialId = license.Id, ClinicianId = Clinician.Id, Kind = RevisionKindConstants.Created, RevisedTimestamp = Day(6, 1), Type = license.Type, ExpiryDate = license.ExpiryDate });
        AddVerification(license.Id, VerificationStatusConstants.Verified, checkedAt: Day(6, 10));
        AddVerification(license.Id, VerificationStatusConstants.Discrepancy, checkedAt: Day(6, 25));
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = Clinician.Id, ListName = "OIG LEIE", Source = VerificationSourceConstants.NpiDataExclusion, Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = Day(6, 12) });
        context.ExclusionCheck.Add(new DbEntity.ExclusionCheck { ClinicianId = Clinician.Id, ListName = "OIG LEIE", Source = VerificationSourceConstants.NpiDataExclusion, Outcome = ExclusionOutcomeConstants.Clear, CheckedTimestamp = Day(7, 12) });
        context.ReferenceRequest.Add(new DbEntity.ReferenceRequest
        {
            ClinicianId = Clinician.Id, RefereeName = "Dr. Park", RefereeEmail = "park@example.com", TokenHash = new string('a', 64),
            RequestedTimestamp = Day(6, 5), ExpiresTimestamp = Day(7, 5), RespondedTimestamp = Day(6, 22), Status = ReferenceStatusConstants.Received,
        });
        context.SaveChanges();

        var file = await Files.Get(At(Day(6, 15)));

        Assert.Single(file.Credentials.Single().Verifications);
        Assert.Equal(CredentialStatusConstants.Verified, file.Credentials.Single().Status);
        Assert.Single(file.ExclusionChecks);
        var reference = Assert.Single(file.References);
        Assert.Null(reference.RespondedTimestamp);
        Assert.NotNull((await Files.Get(At(Day(6, 30)))).References.Single().RespondedTimestamp);
    }

    [Fact]
    public async Task OnlyStaffWhoMayExport_CanReadTheFile_AndThePdfIsLogged()
    {
        AddCredential(Clinician.Id, expiry: new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var pdf = await Files.GetPdf(At(Day(6, 20)));
        Assert.EndsWith("2026-06-20.pdf", pdf.FileName);
        var log = await context.ReportExport.AsNoTracking().SingleAsync();
        Assert.Equal("clinician-file", log.ReportKey);
        Assert.Contains(Clinician.Id.ToString(), log.Parameters);

        SignInAs(AddStaff(StaffRoleConstants.Executive).Id);
        Assert.NotNull(await Files.Get(At(Day(6, 20))));
        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        Assert.NotNull(await Files.Get(At(Day(6, 20))));
        foreach (var role in new[] { StaffRoleConstants.Recruiter, StaffRoleConstants.Viewer })
        {
            SignInAs(AddStaff(role).Id);
            await Assert.ThrowsAsync<ForbiddenException>(() => Files.Get(At(Day(6, 20))));
            await Assert.ThrowsAsync<ForbiddenException>(() => Files.GetPdf(At(Day(6, 20))));
        }

        SignInAs(Clinician.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Files.Get(At(Day(6, 20))));
    }

    [Fact]
    public async Task AnUnknownClinician_IsNotFound()
        => await Assert.ThrowsAsync<EntityNotFoundException>(() => Files.Get(new ClinicianFileQueryModel { ClinicianId = Guid.NewGuid(), DaysAgo = 0 }));

    [Fact]
    public void Resolve_IgnoresRevisionsAfterTheDay_AndAnEditOnTheDayCounts()
    {
        var credential = new DbEntity.Credential { Type = CredentialTypeConstants.StateLicense };
        DbEntity.CredentialRevision Rev(RevisionKindConstants kind, DateTime when, int expiryYear)
            => new() { Kind = kind, RevisedTimestamp = when, Type = CredentialTypeConstants.StateLicense, ExpiryDate = new DateTime(expiryYear, 1, 1) };
        var revisions = new[] { Rev(RevisionKindConstants.Created, Day(6, 1), 2027), Rev(RevisionKindConstants.Updated, Day(6, 10).AddHours(15), 2028), Rev(RevisionKindConstants.Updated, Day(6, 20), 2029) };

        Assert.Equal(2028, ClinicianFileRules.Resolve(credential, revisions, ClinicianFileRules.EndOfDay(Day(6, 10)))!.ExpiryDate!.Value.Year);
        Assert.Equal(2027, ClinicianFileRules.Resolve(credential, revisions, ClinicianFileRules.EndOfDay(Day(6, 9)))!.ExpiryDate!.Value.Year);
        Assert.Null(ClinicianFileRules.Resolve(credential, revisions, ClinicianFileRules.EndOfDay(Day(5, 31))));
    }
}
