using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Signature.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Signature;

public class SignatureTests : TestBase
{
    public SignatureTests(ITestOutputHelper output) : base(output)
    {
    }

    // A one-pixel PNG.
    private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";

    [Fact]
    public async Task TheClinicianSigns_AndTheRecordHoldsWhoWhatWhenAndAHashOfTheWords()
    {
        SignInAs(Clinician.Id);
        var model = await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "  Dana Reyes " });

        Assert.Equal("Dana Reyes", model.TypedName);
        Assert.Equal(FcraDisclosure.EntityType, model.EntityType);
        Assert.Equal(Clinician.Id, model.ClinicianId);
        Assert.False(model.SignedByStaff);
        Assert.False(model.HasDrawnSignature);
        Assert.Equal(SignatureService.Hash(FcraDisclosure.Text, FcraDisclosure.ConsentText), model.ContentSha256);
        Assert.Equal(64, model.ContentSha256.Length);
        Assert.Equal(FcraDisclosure.ConsentText, model.ConsentText);
        Assert.Single(context.Signature);
    }

    [Fact]
    public async Task ADrawnSignature_IsStoredInTheDocumentStore_AndOnlyAPngIsAccepted()
    {
        SignInAs(Clinician.Id);
        var model = await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes", DrawnSignaturePng = TinyPng });
        Assert.True(model.HasDrawnSignature);
        Assert.NotNull(context.Signature.AsNoTracking().Single().ImageStorageKey);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes", DrawnSignaturePng = Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }) }));
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes", DrawnSignaturePng = "not base64 !!" }));
        Assert.Single(context.Signature);
    }

    [Fact]
    public async Task StaffCannotSignTheDisclosureForAClinician()
    {
        SignInAs(Admin.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Staff Member" }));
        Assert.Empty(context.Signature);
    }

    [Fact]
    public async Task ATypedNameIsRequired()
    {
        SignInAs(Clinician.Id);
        Assert.ThrowsAny<Exception>(() => new SignModel { TypedName = " " }.Validate());
        await Assert.ThrowsAsync<RequestValidationException>(() => Signatures.Record(
            new SignatureRequest(Clinician.Id, "X", Guid.NewGuid(), 1, "content", "consent", " ", null), false));
    }

    [Fact]
    public async Task SigningAgain_AddsARow_AndNothingIsUpdatedInPlace()
    {
        SignInAs(Clinician.Id);
        var first = await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes" });
        Now = Now.AddDays(1);
        var second = await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes" });
        Assert.NotEqual(first.SignatureId, second.SignatureId);
        Assert.Equal(2, context.Signature.Count());
        Assert.Equal(second.SignatureId, (await Signatures.GetFcraDisclosure(Clinician.Id)).Signature!.SignatureId);
    }

    [Fact]
    public async Task TheDisclosure_ShowsItsTextAndWhetherItIsSigned_OnlyToStaffOrTheClinician()
    {
        SignInAs(Admin.Id);
        var before = await Signatures.GetFcraDisclosure(Clinician.Id);
        Assert.Equal(FcraDisclosure.Text, before.Text);
        Assert.Null(before.Signature);

        SignInAs(Clinician.Id);
        await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes" });
        Assert.NotNull((await Signatures.GetFcraDisclosure(Clinician.Id)).Signature);

        SignInAs(AddClinician().Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Signatures.GetFcraDisclosure(Clinician.Id));
    }

    [Fact]
    public async Task ASignatureRecord_CanBeReadByStaffAndItsClinician_ButNotAnotherClinician()
    {
        SignInAs(Clinician.Id);
        var model = await Signatures.CreateFcraDisclosure(new SignModel { TypedName = "Dana Reyes" });
        Assert.Equal(model.SignatureId, (await Signatures.Get(model.SignatureId)).SignatureId);
        SignInAs(Admin.Id);
        Assert.Equal(model.SignatureId, (await Signatures.Get(model.SignatureId)).SignatureId);
        SignInAs(AddClinician().Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Signatures.Get(model.SignatureId));
    }
}
