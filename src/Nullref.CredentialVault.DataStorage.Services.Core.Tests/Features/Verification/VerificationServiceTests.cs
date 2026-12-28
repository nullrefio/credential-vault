using Nullref.CredentialVault.Integrations.NpiData.Models;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Verification.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Verification;

public class VerificationServiceTests : TestBase
{
    public VerificationServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    [Fact]
    public async Task Record_VerifiedWithoutEvidence_Rejected()
    {
        var credential = AddCredential(Clinician.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = VerificationStatusConstants.Verified,
        }));
    }

    [Theory]
    [InlineData(VerificationStatusConstants.Failed)]
    [InlineData(VerificationStatusConstants.Discrepancy)]
    [InlineData(VerificationStatusConstants.NotFoundInSource)]
    public async Task Record_NegativeResultWithoutNotes_Rejected(VerificationStatusConstants status)
    {
        var credential = AddCredential(Clinician.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = status,
        }));
    }

    [Fact]
    public async Task Record_VerifiedWithEvidence_RecordsWhoAndSetsTheStatus()
    {
        var credential = AddCredential(Clinician.Id, expiry: Now.AddDays(300));
        var document = AddDocument(Clinician.Id, credential.Id);

        var result = await Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = VerificationStatusConstants.Verified,
            EvidenceDocumentId = document.Id,
            Notes = "Checked on the board site.",
        });

        Assert.Equal(VerificationStatusConstants.Verified, result.Status);
        Assert.Equal(Admin.Id, result.CheckedByUserId);
        Assert.Equal(CredentialStatusConstants.Verified, (await context.Credential.AsNoTracking().SingleAsync(x => x.Id == credential.Id)).Status);
    }

    [Fact]
    public async Task Record_EvidenceFromAnotherClinician_Rejected()
    {
        var credential = AddCredential(Clinician.Id);
        var document = AddDocument(AddClinician().Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = VerificationStatusConstants.Verified,
            EvidenceDocumentId = document.Id,
        }));
    }

    [Fact]
    public async Task Record_AsRecruiter_Forbidden()
    {
        var credential = AddCredential(Clinician.Id);
        var document = AddDocument(Clinician.Id);
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = VerificationStatusConstants.Verified,
            EvidenceDocumentId = document.Id,
        }));
    }

    [Fact]
    public async Task Record_Discrepancy_FlagsTheCredentialAndRaisesAnAlert()
    {
        var credential = AddCredential(Clinician.Id);

        await Verification().Record(new RecordVerificationModel
        {
            CredentialId = credential.Id,
            Status = VerificationStatusConstants.Discrepancy,
            Notes = "Name on the board record does not match.",
        });

        Assert.Equal(CredentialStatusConstants.Flagged, (await context.Credential.AsNoTracking().SingleAsync(x => x.Id == credential.Id)).Status);
        Assert.Equal(AlertTypeConstants.Discrepancy, (await context.Alert.AsNoTracking().SingleAsync()).Type);
    }

    [Fact]
    public async Task RunAutomatic_NoSourceCanCheck_RequiresAPersonAndWritesNothing()
    {
        var clinician = AddClinician("1234567893");
        var credential = AddCredential(clinician.Id, state: "TX", number: "A12345");

        var result = await Verification(new NpiDataLicenseVerifier(npiData)).RunAutomatic(credential.Id);

        Assert.True(result.RequiresManual);
        Assert.Null(result.Verification);
        Assert.Equal(0, await context.Verification.CountAsync());
    }

    [Fact]
    public async Task RunAutomatic_NonLicenseCredential_RequiresAPerson()
    {
        var credential = AddCredential(Clinician.Id, CredentialTypeConstants.DeaRegistration, state: null);

        var result = await Verification(new NpiDataLicenseVerifier(npiData)).RunAutomatic(credential.Id);

        Assert.True(result.RequiresManual);
    }

    [Fact]
    public async Task RunAutomatic_BoardRowCurrent_VerifiesAndAdoptsTheBoardExpiry()
    {
        var clinician = AddClinician("1234567893");
        var credential = AddCredential(clinician.Id, state: "TX", number: "A12345", expiry: Now.AddDays(10));
        var boardExpiry = Now.AddDays(400).Date;
        npiData.Records["1234567893"] = new NpiProviderRecord
        {
            Npi = "1234567893",
            Found = true,
            StateLicenses = [new NpiStateLicense { StateCode = "TX", Number = "A12345", Found = true, IsCurrent = true, HasPublicDiscipline = false, ExpirationDate = boardExpiry }],
        };

        var result = await Verification(new NpiDataLicenseVerifier(npiData)).RunAutomatic(credential.Id);

        Assert.False(result.RequiresManual);
        Assert.Equal(VerificationStatusConstants.Verified, result.Verification!.Status);
        var saved = await context.Credential.AsNoTracking().SingleAsync(x => x.Id == credential.Id);
        Assert.Equal(boardExpiry, saved.ExpiryDate);
        Assert.Equal(CredentialStatusConstants.Verified, saved.Status);
    }

    [Fact]
    public async Task RunAutomatic_AsViewer_Forbidden()
    {
        var credential = AddCredential(Clinician.Id);
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Verification().RunAutomatic(credential.Id));
    }

    [Fact]
    public async Task GetHistory_AnotherClinician_Forbidden()
    {
        var credential = AddCredential(Clinician.Id);
        SignInAs(AddClinician().Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Verification().GetHistory(credential.Id));
    }

    [Fact]
    public async Task GetHistory_TheClinicianThemselves_NewestFirst()
    {
        var credential = AddCredential(Clinician.Id);
        AddVerification(credential.Id, VerificationStatusConstants.Verified, checkedAt: Now.AddDays(-5));
        AddVerification(credential.Id, VerificationStatusConstants.Discrepancy, checkedAt: Now.AddDays(-1));
        SignInAs(Clinician.Id);

        var history = await Verification().GetHistory(credential.Id);

        Assert.Equal(VerificationStatusConstants.Discrepancy, history.Items.First().Status);
        Assert.Equal(2, history.Items.Count());
    }
}
