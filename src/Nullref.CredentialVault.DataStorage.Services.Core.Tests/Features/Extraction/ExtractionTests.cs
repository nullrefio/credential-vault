using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Extraction.Models;
using Nullref.CredentialVault.Integrations.DocumentReading.Models;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Extraction;

public class ExtractionTests : TestBase
{
    public ExtractionTests(ITestOutputHelper output) : base(output)
    {
    }

    private async Task<Guid> Upload(string fileName, bool demo = true, bool simulate = true)
    {
        var clinician = context.Clinician.Single(x => x.Id == Clinician.Id);
        clinician.IsDemo = demo;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var document = await Documents(new InMemoryDocumentStore(), simulate).Upload(new UploadCredentialDocumentModel
            { ClinicianId = Clinician.Id, FileName = fileName, ContentType = "application/pdf", Content = [1, 2, 3, 4, 5] });
        return document.CredentialDocumentId;
    }

    [Fact]
    public async Task ADemoLicenseFileIsReadForNumberStateAndExpiry()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf");
        var read = await Extraction().Find(id);

        Assert.Equal(ExtractionStatusConstants.Ready, read.Status);
        Assert.Equal(CredentialTypeConstants.StateLicense, read.Type);
        Assert.Equal("123456", read.Number!.Value);
        Assert.Equal("TX", read.IssuingState!.Value);
        Assert.Equal("RN", read.SubType!.Value);
        Assert.Equal("2027-08-31", read.ExpiryDate!.Value);
        Assert.All(new[] { read.Number, read.IssuingState, read.ExpiryDate, read.IssuingBody }, f => Assert.InRange(f!.Confidence, 0.82, 0.98));
    }

    [Fact]
    public async Task AFileTheReaderCannotReadLeavesAnEmptyResult_AndTheUploadStillWorks()
    {
        var id = await Upload("scan0001.pdf");
        var read = await Extraction().Find(id);
        Assert.Equal(ExtractionStatusConstants.NotRead, read.Status);
        Assert.Null(read.Number);
        Assert.NotNull(read.Error);
        Assert.Single(context.CredentialDocument);
    }

    [Fact]
    public async Task ARealClinicianGetsNoSimulatedReading()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf", demo: false);
        var read = await Extraction().Find(id);
        Assert.Equal(ExtractionStatusConstants.NotRead, read.Status);
        Assert.Null(read.Number);
    }

    [Fact]
    public async Task WithTheFlagOffNothingIsRead_EvenForADemoClinician()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf", demo: true, simulate: false);
        Assert.Equal(ExtractionStatusConstants.NotRead, (await Extraction().Find(id)).Status);
    }

    [Fact]
    public async Task AcceptingWritesAnUnverifiedCredential_NeverAVerification()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf");
        var accepted = await Extraction().CreateAcceptance(new AcceptExtractionModel
        {
            CredentialDocumentId = id, Type = CredentialTypeConstants.StateLicense, SubType = "RN", IssuingState = "TX", IssuingBody = "TX Board of Nursing",
            Number = "123456", ExpiryDate = new LocalDate(2027, 8, 31),
        });

        Assert.Equal(ExtractionStatusConstants.Accepted, accepted.Status);
        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.Id == accepted.CredentialId);
        Assert.Equal(CredentialStatusConstants.Unverified, credential.Status);
        Assert.Empty(context.Verification);
        Assert.Equal(credential.Id, (await context.CredentialDocument.AsNoTracking().SingleAsync()).CredentialId);
        var row = await context.DocumentExtraction.AsNoTracking().SingleAsync();
        Assert.NotNull(row.AcceptedByUserId);
    }

    [Fact]
    public async Task APersonMayCorrectAValueBeforeAccepting()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf");
        var accepted = await Extraction().CreateAcceptance(new AcceptExtractionModel
        {
            CredentialDocumentId = id, Type = CredentialTypeConstants.StateLicense, IssuingState = "TX", Number = "123457", ExpiryDate = new LocalDate(2027, 9, 30),
        });
        Assert.Equal("123457", (await context.Credential.AsNoTracking().SingleAsync(x => x.Id == accepted.CredentialId)).Number);
    }

    [Fact]
    public async Task AnExtractionCanBeAcceptedOnlyOnce_AndDismissingLeavesNothingBehind()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf");
        var model = new AcceptExtractionModel { CredentialDocumentId = id, Type = CredentialTypeConstants.StateLicense, IssuingState = "TX", Number = "123456" };
        await Extraction().CreateAcceptance(model);
        await Assert.ThrowsAsync<RequestValidationException>(() => Extraction().CreateAcceptance(model));

        var other = await Upload("license-FL-RN-777-2027-01-01.pdf");
        var dismissed = await Extraction().Dismiss(other);
        Assert.Equal(ExtractionStatusConstants.Dismissed, dismissed.Status);
        Assert.Single(context.Credential);
    }

    [Fact]
    public async Task ARecordOfAHealthItemIsHiddenFromASeatThatMayNotSeeHealthResults()
    {
        var id = await Upload("tb-2026-10-01.pdf");
        Assert.Equal(CredentialTypeConstants.TbTest, (await Extraction().Find(id)).Type);

        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Extraction().Find(id));

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        var accepted = await Extraction().CreateAcceptance(new AcceptExtractionModel
            { CredentialDocumentId = id, Type = CredentialTypeConstants.TbTest, SubType = "TB (IGRA)", IssueDate = new LocalDate(2026, 10, 1) });
        Assert.Equal(ExtractionStatusConstants.Accepted, accepted.Status);
    }

    [Fact]
    public async Task AnotherClinicianCannotSeeWhatWasReadFromMyDocument()
    {
        var id = await Upload("license-TX-RN-123456-2027-08-31.pdf");
        SignInAs(AddClinician().Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Extraction().Find(id));
    }

    [Fact]
    public async Task TheReaderNamesTheCertificateKindsItKnows()
    {
        var reader = Extractor();
        var bls = await reader.Extract(new ExtractionRequest("bls-2027-03-01.pdf", "application/pdf", [], null, true));
        Assert.Equal(CredentialTypeConstants.LifeSupportCertificate, bls.Type);
        Assert.Equal("BLS", bls.SubType!.Value);
        Assert.Equal("2027-03-01", bls.ExpiryDate!.Value);
        Assert.False((await reader.Extract(new ExtractionRequest("license-TX-RN-123456-2027-13-45.pdf", "application/pdf", [], null, true))).Read);
    }
}
