using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Screening.Models;
using Nullref.CredentialVault.Integrations.Screening.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Screening;

public class ScreeningOrderTests : TestBase
{
    public ScreeningOrderTests(ITestOutputHelper output) : base(output)
    {
    }

    private void MakeDemo(string? lastName = null)
    {
        Clinician.IsDemo = true;
        if (lastName is not null) Clinician.LastName = lastName;
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static CreateScreeningOrderModel Order(Guid clinicianId, ScreeningKindConstants kind = ScreeningKindConstants.BackgroundCheck, bool authorized = true)
        => new() { ClinicianId = clinicianId, Kind = kind, AuthorizationOnFile = authorized };

    [Fact]
    public async Task ABackgroundCheck_NeedsTheDisclosureSignedOrConfirmed_ADrugScreenDoesNot()
    {
        MakeDemo();
        await Assert.ThrowsAsync<RequestValidationException>(() => Screening().Create(Order(Clinician.Id, authorized: false)));
        Assert.Empty(context.ScreeningOrder);

        var drug = await Screening().Create(Order(Clinician.Id, ScreeningKindConstants.DrugScreen, authorized: false));
        Assert.Equal(ScreeningStatusConstants.Ordered, drug.Status);
    }

    [Fact]
    public async Task ADisclosureTheClinicianSignedInTheApp_IsEnoughAndIsLinkedToTheOrder()
    {
        MakeDemo();
        SignInAs(Clinician.Id);
        var signed = await Signatures.CreateFcraDisclosure(new Core.Features.Signature.Models.SignModel { TypedName = "Dana Reyes" });
        SignInAs(Admin.Id);

        await Screening().Create(Order(Clinician.Id, authorized: false));
        var order = context.ScreeningOrder.AsNoTracking().Single();
        Assert.Equal(signed.SignatureId, order.SignatureId);
        Assert.NotNull(order.AuthorizationConfirmedTimestamp);
    }

    [Fact]
    public async Task Ordering_ForARealClinician_IsRefused_AndLeavesNothingBehind()
    {
        // Not a demo clinician: the simulated vendor never screens a real person and the real adapter answers NotConfigured.
        await Assert.ThrowsAsync<RequestValidationException>(() => Screening().Create(Order(Clinician.Id)));
        Assert.Empty(context.ScreeningOrder);
    }

    [Fact]
    public async Task Ordering_WithSimulationOff_IsRefusedEvenForADemoClinician()
    {
        MakeDemo();
        await Assert.ThrowsAsync<RequestValidationException>(() => Screening(simulate: false).Create(Order(Clinician.Id)));
        Assert.Empty(context.ScreeningOrder);
    }

    [Fact]
    public async Task ADuplicateOpenOrder_IsRefused_ButADifferentKindIsFine()
    {
        MakeDemo();
        await Screening().Create(Order(Clinician.Id));
        await Assert.ThrowsAsync<EntityExistsException>(() => Screening().Create(Order(Clinician.Id)));
        await Screening().Create(Order(Clinician.Id, ScreeningKindConstants.DrugScreen));
        Assert.Equal(2, context.ScreeningOrder.Count());
    }

    [Fact]
    public async Task AViewerCannotOrder()
    {
        MakeDemo();
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Screening().Create(Order(Clinician.Id)));
    }

    [Fact]
    public async Task TheSimulatedOrder_MovesThroughItsStagesByTime_AndEndsClear()
    {
        MakeDemo();
        var created = await Screening().Create(Order(Clinician.Id));
        Assert.StartsWith("SIM-", context.ScreeningOrder.Single().VendorReference);
        var service = Screening();

        Assert.Equal(0, await service.Advance());
        Now = Now.AddSeconds(11);
        Assert.Equal(1, await service.Advance());
        Assert.Equal(ScreeningStatusConstants.Invited, context.ScreeningOrder.AsNoTracking().Single().Status);
        Assert.True(context.Message.Any(x => x.Kind == MessageKindConstants.ScreeningInvite));

        Now = Now.AddSeconds(15);
        await service.Advance();
        Assert.Equal(ScreeningStatusConstants.InProgress, context.ScreeningOrder.AsNoTracking().Single().Status);

        Now = Now.AddSeconds(30);
        await service.Advance();
        var done = context.ScreeningOrder.AsNoTracking().Single();
        Assert.Equal(ScreeningStatusConstants.Complete, done.Status);
        Assert.Equal(HealthResultConstants.Clear, done.Outcome);
        Assert.Equal(created.ScreeningOrderId, done.Id);

        var credential = context.Credential.AsNoTracking().Single(x => x.Type == CredentialTypeConstants.BackgroundCheck);
        Assert.Equal(HealthResultConstants.Clear, credential.Result);
        Assert.Equal(done.VendorReference, credential.Number);
        Assert.Equal(credential.Id, done.CredentialId);
        Assert.Equal(CredentialStatusConstants.Verified, credential.Status);
        var verification = context.Verification.AsNoTracking().Single(x => x.CredentialId == credential.Id);
        Assert.Equal(VerificationSourceConstants.ScreeningVendor, verification.Source);
        Assert.Equal(VerificationStatusConstants.Verified, verification.Status);
        Assert.Empty(context.Alert.Where(x => x.Type == AlertTypeConstants.ScreeningAdverse));

        // Done is done: another sweep changes nothing.
        Assert.Equal(0, await service.Advance());
    }

    [Fact]
    public async Task ADrugScreenThatIsClear_IsRecordedNegative()
    {
        MakeDemo();
        await Screening().Create(Order(Clinician.Id, ScreeningKindConstants.DrugScreen));
        Now = Now.AddMinutes(2);
        await Screening().Advance();
        await Screening().Advance();
        var credential = context.Credential.AsNoTracking().Single(x => x.Type == CredentialTypeConstants.DrugScreen);
        Assert.Equal(HealthResultConstants.Negative, credential.Result);
    }

    [Fact]
    public async Task ACompleteOrder_JumpsStraightToTheOutcome_WhenTheSweepWasAway()
    {
        MakeDemo();
        await Screening().Create(Order(Clinician.Id));
        Now = Now.AddMinutes(5);
        Assert.Equal(1, await Screening().Advance());
        Assert.Equal(ScreeningStatusConstants.Complete, context.ScreeningOrder.AsNoTracking().Single().Status);
    }

    [Fact]
    public async Task AConsiderOutcome_FlagsTheCredential_RaisesAnAlert_AndRejectsNothing()
    {
        MakeDemo(SimulatedScreeningVendor.ConsiderLastName);
        await Screening().Create(Order(Clinician.Id));
        Now = Now.AddMinutes(5);
        await Screening().Advance();

        var credential = context.Credential.AsNoTracking().Single(x => x.Type == CredentialTypeConstants.BackgroundCheck);
        Assert.Equal(HealthResultConstants.Consider, credential.Result);
        Assert.Equal(CredentialStatusConstants.Flagged, credential.Status);
        Assert.Equal(VerificationStatusConstants.Discrepancy, context.Verification.AsNoTracking().Single(x => x.CredentialId == credential.Id).Status);
        var alert = Assert.Single(context.Alert.AsNoTracking().Where(x => x.Type == AlertTypeConstants.ScreeningAdverse));
        Assert.Equal(Clinician.Id, alert.ClinicianId);
        Assert.NotNull(context.Clinician.AsNoTracking().SingleOrDefault(x => x.Id == Clinician.Id));
    }

    [Fact]
    public async Task TheOutcome_IsHiddenFromASeatWithoutHealthRecordView_AndShownToACredentialer()
    {
        MakeDemo();
        await Screening().Create(Order(Clinician.Id));
        Now = Now.AddMinutes(5);
        await Screening().Advance();

        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        var hidden = (await Screening().Get(Clinician.Id)).Items.Single();
        Assert.Equal(ScreeningStatusConstants.Complete, hidden.Status);
        Assert.Null(hidden.Outcome);
        Assert.Null(hidden.CredentialId);

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        Assert.Equal(HealthResultConstants.Clear, (await Screening().Get(Clinician.Id)).Items.Single().Outcome);

        SignInAs(Clinician.Id);
        Assert.Equal(HealthResultConstants.Clear, (await Screening().Get(Clinician.Id)).Items.Single().Outcome);
    }

    [Fact]
    public async Task AnotherClinician_CannotListMyOrders()
    {
        MakeDemo();
        await Screening().Create(Order(Clinician.Id));
        var other = AddClinician();
        SignInAs(other.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Screening().Get(Clinician.Id));
    }

    [Fact]
    public async Task Cancelling_StopsTheOrder_AndAFinishedOneCannotBeCancelled()
    {
        MakeDemo();
        var created = await Screening().Create(Order(Clinician.Id));
        var cancelled = await Screening().Cancel(created.ScreeningOrderId);
        Assert.Equal(ScreeningStatusConstants.Cancelled, cancelled.Status);
        Now = Now.AddMinutes(5);
        Assert.Equal(0, await Screening().Advance());

        await Assert.ThrowsAsync<RequestValidationException>(() => Screening().Cancel(created.ScreeningOrderId));
    }

    [Fact]
    public async Task TheRealAdapter_AnswersNotConfigured_AndNeverThrows()
    {
        var real = new CheckrScreeningVendor(new ScreeningSettings(), Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        Assert.False(real.Available(true));
        var placed = await real.Order(new(ScreeningKindConstants.BackgroundCheck, new(Guid.NewGuid(), "A", "B", null, null, true), "Standard"));
        Assert.False(placed.Placed);
        Assert.Null(await real.GetStatus(new("x", ScreeningKindConstants.DrugScreen, Now, Now, "B", true)));
    }
}
