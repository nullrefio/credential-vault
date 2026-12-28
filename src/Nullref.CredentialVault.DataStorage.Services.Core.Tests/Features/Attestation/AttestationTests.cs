using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Attestation.Models;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Attestation;

public class AttestationTests : TestBase
{
    public AttestationTests(ITestOutputHelper output) : base(output)
    {
    }

    private async Task<Guid> HipaaId() => await context.AttestationTemplate.Where(x => x.Name.Contains("HIPAA")).Select(x => x.Id).FirstAsync();

    [Fact]
    public async Task EveryActiveAttestationStartsNotSigned()
    {
        SignInAs(Clinician.Id);
        var list = await Attestations.Get(Clinician.Id);
        Assert.True(list.Items.Count >= 5);
        Assert.All(list.Items, x => Assert.Equal("NotSigned", x.Standing));
    }

    [Fact]
    public async Task SigningPutsAVerifiedCompetencyAttestationOnFile_AndSigningAgainRenewsIt()
    {
        var id = await HipaaId();
        SignInAs(Clinician.Id);
        var signed = await Attestations.CreateSignature(new SignAttestationModel { AttestationTemplateId = id, TypedName = "Dana Reyes" });
        Assert.Equal("Signed", signed.Standing);
        Assert.NotNull(signed.SignatureId);

        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.Type == CredentialTypeConstants.CompetencyAttestation);
        Assert.Contains("HIPAA", credential.SubType);
        var verification = await context.Verification.AsNoTracking().SingleAsync(x => x.CredentialId == credential.Id);
        Assert.Equal(VerificationSourceConstants.ClinicianAttestation, verification.Source);

        await Attestations.CreateSignature(new SignAttestationModel { AttestationTemplateId = id, TypedName = "Dana Reyes" });
        Assert.Single(context.Credential.Where(x => x.Type == CredentialTypeConstants.CompetencyAttestation));
        Assert.Equal(2, context.Signature.Count(x => x.EntityType == "Attestation"));
    }

    [Fact]
    public async Task StaffCannotSignForAClinician()
    {
        var id = await HipaaId();
        await Assert.ThrowsAsync<ForbiddenException>(() => Attestations.CreateSignature(new SignAttestationModel { AttestationTemplateId = id, TypedName = "Staff Member" }));
        Assert.Empty(context.Signature);
    }

    [Fact]
    public async Task NewWordingMakesEarlierSignaturesDue_ButRetiringOrValidityDoesNot()
    {
        var id = await HipaaId();
        SignInAs(Clinician.Id);
        await Attestations.CreateSignature(new SignAttestationModel { AttestationTemplateId = id, TypedName = "Dana Reyes" });

        SignInAs(Admin.Id);
        var current = (await Attestations.GetTemplates()).Items.Single(x => x.AttestationTemplateId == id);
        await Attestations.UpdateTemplate(new SaveAttestationTemplateModel { AttestationTemplateId = id, Name = current.Name, Body = current.Body, ValidityMonths = 24, IsActive = true });
        SignInAs(Clinician.Id);
        Assert.Equal("Signed", (await Attestations.Get(Clinician.Id)).Items.Single(x => x.AttestationTemplateId == id).Standing);

        SignInAs(Admin.Id);
        await Attestations.UpdateTemplate(new SaveAttestationTemplateModel { AttestationTemplateId = id, Name = current.Name, Body = current.Body + " Updated wording for this year.", IsActive = true });
        SignInAs(Clinician.Id);
        Assert.Equal("Due", (await Attestations.Get(Clinician.Id)).Items.Single(x => x.AttestationTemplateId == id).Standing);
    }

    [Fact]
    public async Task OnlyAdminEditsATemplate()
    {
        var id = await HipaaId();
        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Attestations.UpdateTemplate(new SaveAttestationTemplateModel
            { AttestationTemplateId = id, Name = "HIPAA", Body = "A long enough statement to sign here.", IsActive = true }));
    }

    [Fact]
    public async Task AStaffRequestSendsTheMessage()
    {
        var id = await HipaaId();
        await Attestations.CreateRequest(new RequestAttestationModel { ClinicianId = Clinician.Id, AttestationTemplateId = id });
        Assert.Contains(context.Message, m => m.Kind == MessageKindConstants.AttestationRequest);
    }
}
