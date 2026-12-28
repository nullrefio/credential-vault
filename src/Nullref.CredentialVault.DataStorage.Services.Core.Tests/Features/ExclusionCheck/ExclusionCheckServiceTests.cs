using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.ExclusionCheck.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.ExclusionCheck;

public class ExclusionCheckServiceTests : TestBase
{
    private const string Npi = "1234567893";

    public ExclusionCheckServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private DbEntity.Clinician WithNpi(NpiProviderRecord? record)
    {
        var clinician = AddClinician(Npi);
        if (record is not null) npiData.Records[Npi] = record;
        return clinician;
    }

    private static NpiProviderRecord Record(params NpiExclusionEntry[] exclusions)
        => new() { Npi = Npi, Found = true, IsActive = true, Exclusions = exclusions.ToList() };

    [Fact]
    public async Task Run_ClinicianWithoutNpi_NeedsManualReviewAndNeverCallsNpiData()
    {
        var result = await Exclusions.Run(Clinician.Id);

        Assert.True(result.NeedsManualReview);
        Assert.False(result.AnyListed);
        var row = Assert.Single(await context.ExclusionCheck.AsNoTracking().ToListAsync());
        Assert.Equal(ExclusionOutcomeConstants.ManualReviewNeeded, row.Outcome);
        Assert.Empty(npiData.RecordCalls);
    }

    [Fact]
    public async Task Run_NpiNppesDoesNotKnow_NeedsManualReview()
    {
        var clinician = AddClinician(Npi); // no record registered, so the gateway reports Found = false

        var result = await Exclusions.Run(clinician.Id);

        Assert.True(result.NeedsManualReview);
        Assert.Equal(ExclusionOutcomeConstants.ManualReviewNeeded, Assert.Single(result.Checks).Outcome);
    }

    [Fact]
    public async Task Run_NoListings_ClearAndCredentialVerified()
    {
        var clinician = WithNpi(Record());

        var result = await Exclusions.Run(clinician.Id);

        Assert.False(result.AnyListed);
        Assert.Equal(ExclusionOutcomeConstants.Clear, Assert.Single(result.Checks).Outcome);
        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.ClinicianId == clinician.Id && x.Type == CredentialTypeConstants.ExclusionStatus);
        Assert.Equal(CredentialStatusConstants.Verified, credential.Status);
        Assert.Empty(notifications.Alerts);
    }

    [Fact]
    public async Task Run_ListedOnLeie_ListedFlaggedAndAlerted()
    {
        var clinician = WithNpi(Record(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = true, Detail = "1128(a)(1)" }));

        var result = await Exclusions.Run(clinician.Id);

        Assert.True(result.AnyListed);
        Assert.Equal(ExclusionOutcomeConstants.Listed, Assert.Single(result.Checks).Outcome);
        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.ClinicianId == clinician.Id && x.Type == CredentialTypeConstants.ExclusionStatus);
        Assert.Equal(CredentialStatusConstants.Flagged, credential.Status);
        var alert = await context.Alert.AsNoTracking().SingleAsync(x => x.ClinicianId == clinician.Id);
        Assert.Equal(AlertTypeConstants.ExclusionHit, alert.Type);
        Assert.Single(notifications.Alerts);
    }

    [Fact]
    public async Task Run_PreviouslyListedButNoLongerCurrent_Clear()
    {
        var clinician = WithNpi(Record(new NpiExclusionEntry { ListName = "SAM.gov", IsCurrent = false }));

        var result = await Exclusions.Run(clinician.Id);

        Assert.False(result.AnyListed);
        Assert.Equal(ExclusionOutcomeConstants.Clear, Assert.Single(result.Checks).Outcome);
    }

    [Fact]
    public async Task Run_TwiceOnTheSameDay_RaisesOneAlert()
    {
        var clinician = WithNpi(Record(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = true }));

        await Exclusions.Run(clinician.Id);
        await Exclusions.Run(clinician.Id);

        Assert.Equal(1, await context.Alert.CountAsync(x => x.ClinicianId == clinician.Id));
        Assert.Equal(2, await context.ExclusionCheck.CountAsync(x => x.ClinicianId == clinician.Id)); // history is append-only
    }

    [Fact]
    public async Task Run_NpiDataUnavailable_ReportsItAndWritesNothing()
    {
        var clinician = WithNpi(Record());
        npiData.Unavailable = true;

        var result = await Exclusions.Run(clinician.Id);

        Assert.True(result.Unavailable);
        Assert.Empty(result.Checks);
        Assert.Equal(0, await context.ExclusionCheck.CountAsync());
        Assert.Equal(0, await context.Credential.CountAsync(x => x.Type == CredentialTypeConstants.ExclusionStatus));
    }

    [Fact]
    public async Task Run_AsViewer_Forbidden()
    {
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Exclusions.Run(Clinician.Id));
    }

    [Fact]
    public async Task Run_AsClinician_Forbidden()
    {
        SignInAs(Clinician.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Exclusions.Run(Clinician.Id));
    }

    [Fact]
    public async Task RecordManual_ClearWithEvidence_RecordsWhoAndVerifiesTheStanding()
    {
        var document = AddDocument(Clinician.Id);

        var row = await Exclusions.RecordManual(new RecordManualExclusionModel
        {
            ClinicianId = Clinician.Id,
            ListName = "OIG LEIE",
            Outcome = ExclusionOutcomeConstants.Clear,
            EvidenceDocumentId = document.Id,
            Detail = "Searched by name and date of birth.",
        });

        Assert.Equal(VerificationSourceConstants.Manual, row.Source);
        Assert.Equal(Admin.Id, row.CheckedByUserId);
        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.ClinicianId == Clinician.Id && x.Type == CredentialTypeConstants.ExclusionStatus);
        Assert.Equal(CredentialStatusConstants.Verified, credential.Status);
    }

    [Fact]
    public async Task RecordManual_EvidenceFromAnotherClinician_Rejected()
    {
        var other = AddClinician();
        var document = AddDocument(other.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Exclusions.RecordManual(new RecordManualExclusionModel
        {
            ClinicianId = Clinician.Id,
            ListName = "OIG LEIE",
            Outcome = ExclusionOutcomeConstants.Clear,
            EvidenceDocumentId = document.Id,
        }));
    }

    [Fact]
    public async Task RecordManual_OutcomeThatIsNotClearOrListed_Rejected()
    {
        var document = AddDocument(Clinician.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Exclusions.RecordManual(new RecordManualExclusionModel
        {
            ClinicianId = Clinician.Id,
            ListName = "OIG LEIE",
            Outcome = ExclusionOutcomeConstants.ManualReviewNeeded,
            EvidenceDocumentId = document.Id,
        }));
    }

    [Fact]
    public async Task GetLatest_ReturnsTheNewestRowPerList()
    {
        var clinician = WithNpi(Record(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = true }));
        await Exclusions.Run(clinician.Id);
        Now = Now.AddDays(1);
        npiData.Records[Npi] = Record(new NpiExclusionEntry { ListName = "OIG LEIE", IsCurrent = false });
        await Exclusions.Run(clinician.Id);

        var latest = await Exclusions.GetLatest(clinician.Id);

        Assert.Equal(ExclusionOutcomeConstants.Clear, Assert.Single(latest.Items).Outcome);
    }
}
