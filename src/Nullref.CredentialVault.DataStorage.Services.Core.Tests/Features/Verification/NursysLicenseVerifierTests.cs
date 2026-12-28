using Microsoft.Extensions.Logging.Abstractions;
using Nullref.CredentialVault.Integrations.Licensing.Models;
using Nullref.CredentialVault.Integrations.Licensing.Nursys;
using Nullref.CredentialVault.Integrations.Licensing.Services;
using Nullref.CredentialVault.Integrations.NpiData.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Verification;

public class NursysLicenseVerifierTests : TestBase
{
    public NursysLicenseVerifierTests(ITestOutputHelper output) : base(output)
    {
    }

    private static NursysLicenseVerifier Verifier(bool simulate = true)
        => new(new NursysGateway(new SimulationSettings { Nursys = simulate }, new NursysSettings(), NullLoggerFactory.Instance));

    private static LicenseCheckRequest Request(string number = "RN123456", bool demo = true, string? profession = "Registered Nurse", string? subType = null, DateTime? expiry = null, bool manual = false)
        => new()
        {
            StateCode = "TX", Number = number, LastName = "Reyes", Profession = profession, SubType = subType, IsDemo = demo,
            RecordedExpiryDate = expiry ?? new DateTime(2028, 8, 31),
            Manual = manual ? new ManualCheckInput { Status = VerificationStatusConstants.Verified } : null,
        };

    [Fact]
    public async Task Verify_ADemoNurseLicense_IsVerifiedThroughNursysAndSaysItIsMultistate()
    {
        var result = await Verifier().Verify(Request());

        Assert.True(result.Handled);
        Assert.Equal(VerificationStatusConstants.Verified, result.Status);
        Assert.Equal(VerificationSourceConstants.Nursys, result.Source);
        Assert.Contains("multistate", result.Notes);
        Assert.Equal(new DateTime(2028, 8, 31), result.ObservedExpiryDate);
        Assert.False(string.IsNullOrEmpty(result.RawResponseHash));
    }

    [Fact]
    public async Task Verify_ASeededTypo_IsNotHandled_SoAPersonLooksAtIt()
        => Assert.False((await Verifier().Verify(Request(number: "RN123400"))).Handled);

    [Fact]
    public async Task Verify_ASeededMismatch_IsADiscrepancyWithTheSourcesExpiry()
    {
        var result = await Verifier().Verify(Request(number: "RN123499"));

        Assert.Equal(VerificationStatusConstants.Discrepancy, result.Status);
        Assert.Equal(new DateTime(2027, 8, 31), result.ObservedExpiryDate);
    }

    [Theory]
    [InlineData("Registered Nurse", null, true)]
    [InlineData("Licensed Practical Nurse", null, true)]
    [InlineData("Nurse Practitioner", null, true)]
    [InlineData("Physician", null, false)]
    [InlineData("Physician", "RN", true)]
    [InlineData(null, null, false)]
    public async Task CanVerify_OnlyANurseLicense(string? profession, string? subType, bool expected)
        => Assert.Equal(expected, await Verifier().CanVerify(Request(profession: profession, subType: subType)));

    [Fact]
    public async Task CanVerify_NeverForARealClinician_WhenTheOnlySourceIsSimulated()
    {
        Assert.False(await Verifier().CanVerify(Request(demo: false)));
        Assert.False((await Verifier().Verify(Request(demo: false))).Handled);
    }

    [Fact]
    public async Task CanVerify_NeverWhenAPersonMadeTheCheck()
        => Assert.False(await Verifier().CanVerify(Request(manual: true)));

    [Fact]
    public async Task Verify_WithTheSimulationOff_UsesTheRealGateway_WhichIsNotConfigured()
    {
        var verifier = Verifier(simulate: false);

        Assert.False(await verifier.CanVerify(Request()));
        Assert.False((await verifier.Verify(Request())).Handled);
    }

    [Fact]
    public async Task TheSelector_AsksTheStateBoardFirstAndNursysAfterIt_AndManualLast()
    {
        var nursys = Verifier();
        var board = new NpiDataLicenseVerifier(new NullNpiDataGateway());
        var selector = new LicenseVerifierSelector([new ManualLicenseVerifier(), nursys, board]);

        // NpiData holds no row for this NPI, so it cannot try; Nursys can.
        Assert.Same(nursys, await selector.Select(Request()));
        // A real clinician's nurse license has no automated source here, so it goes to a person.
        Assert.Null(await selector.Select(Request(demo: false)));
    }

    [Fact]
    public async Task RunAutomatic_ForADemoNurse_WritesANursysVerification_AndTheCredentialIsVerified()
    {
        Clinician.IsDemo = true;
        Clinician.Profession = "Registered Nurse";
        context.Clinician.Update(Clinician);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var license = AddCredential(Clinician.Id, number: "RN123456", expiry: new DateTime(2028, 8, 31, 0, 0, 0, DateTimeKind.Utc));

        var outcome = await Verification(Verifier()).RunAutomaticAsSystem(license.Id);

        Assert.False(outcome.RequiresManual, outcome.Message);
        Assert.Equal("Checked through Nursys.", outcome.Message);
        Assert.Equal(VerificationSourceConstants.Nursys, (await context.Verification.AsNoTracking().SingleAsync()).Source);
        Assert.Equal(CredentialStatusConstants.Verified, (await context.Credential.AsNoTracking().SingleAsync()).Status);
    }
}
