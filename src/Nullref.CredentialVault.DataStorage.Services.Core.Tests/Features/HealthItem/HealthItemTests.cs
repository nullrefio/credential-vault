using Nullref.CredentialVault.DataStorage.Services.Core.Features.Credential.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.CredentialDocument.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.HealthItem.Utilities;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.HealthItem;

public class HealthItemTests : TestBase
{
    public HealthItemTests(ITestOutputHelper output) : base(output)
    {
    }

    private Core.Features.Credential.Services.CredentialService Credentials => new(serviceConfiguration, Status, Readiness, HealthAccess);

    private static DateTime Day(int y, int m, int d) => new(y, m, d, 0, 0, 0, DateTimeKind.Utc);

    private Task<CredentialModel> Create(CredentialTypeConstants type, string? subType, HealthResultConstants? result, LocalDate? resultDate = null, LocalDate? expiry = null)
        => Credentials.Create(new CreateCredentialModel
        {
            ClinicianId = Clinician.Id,
            Type = type,
            SubType = subType,
            Result = result,
            ResultDate = resultDate ?? new LocalDate(2026, 10, 1),
            ExpiryDate = expiry,
            Number = $"H{Guid.NewGuid():N}"[..10],
        });

    // ---- pure rules ----

    [Fact]
    public void ExpiryFor_FollowsTheRule()
    {
        var day = Day(2026, 10, 1);
        Assert.Equal(Day(2027, 10, 1), HealthRules.ExpiryFor(new HealthValidity(HealthValidityKindConstants.Months, 12, null, null), day));
        Assert.Equal(Day(2026, 10, 31), HealthRules.ExpiryFor(new HealthValidity(HealthValidityKindConstants.Days, 30, null, null), day));
        Assert.Null(HealthRules.ExpiryFor(new HealthValidity(HealthValidityKindConstants.None, null, null, null), day));
        Assert.Null(HealthRules.ExpiryFor(null, day));
    }

    [Fact]
    public void ExpiryFor_ASeason_EndsOnThe31stOfMarchAfterAnAutumnShot_AndThisMarchAfterAWinterOne()
    {
        var flu = new HealthValidity(HealthValidityKindConstants.SeasonEnd, null, 3, 31);
        Assert.Equal(Day(2027, 3, 31), HealthRules.ExpiryFor(flu, Day(2026, 10, 1)));
        Assert.Equal(Day(2026, 3, 31), HealthRules.ExpiryFor(flu, Day(2026, 2, 10)));
        Assert.Equal(Day(2026, 3, 31), HealthRules.ExpiryFor(flu, Day(2026, 3, 31)));
    }

    [Theory]
    [InlineData(CredentialTypeConstants.BackgroundCheck, HealthResultConstants.Adverse, false, true)]
    [InlineData(CredentialTypeConstants.BackgroundCheck, HealthResultConstants.Consider, false, true)]
    [InlineData(CredentialTypeConstants.BackgroundCheck, HealthResultConstants.Clear, false, false)]
    [InlineData(CredentialTypeConstants.TbTest, HealthResultConstants.Positive, false, true)]
    [InlineData(CredentialTypeConstants.TbTest, HealthResultConstants.Positive, true, false)]
    [InlineData(CredentialTypeConstants.TbTest, HealthResultConstants.Negative, false, false)]
    [InlineData(CredentialTypeConstants.DrugScreen, HealthResultConstants.Positive, true, true)]
    [InlineData(CredentialTypeConstants.DrugScreen, HealthResultConstants.Negative, false, false)]
    [InlineData(CredentialTypeConstants.Immunization, HealthResultConstants.Positive, false, false)]
    [InlineData(CredentialTypeConstants.Immunization, HealthResultConstants.Negative, false, true)]
    [InlineData(CredentialTypeConstants.Immunization, HealthResultConstants.DeclinedWithExemption, false, false)]
    public void NeedsReview_ReadsAResultByTheKindOfItem(CredentialTypeConstants type, HealthResultConstants result, bool clearance, bool expected)
        => Assert.Equal(expected, HealthRules.NeedsReview(type, result, clearance));

    // ---- writing ----

    [Fact]
    public async Task Create_ATbTestWithAResultDate_GetsItsExpiryFromTheRule()
    {
        var created = await Create(CredentialTypeConstants.TbTest, "TB (IGRA)", HealthResultConstants.Negative);

        Assert.Equal(new LocalDate(2027, 10, 1), created.ExpiryDate);
        Assert.Equal(HealthResultConstants.Negative, created.Result);
    }

    [Fact]
    public async Task Create_ATypedExpiry_WinsOverTheRule()
    {
        var created = await Create(CredentialTypeConstants.TbTest, "TB (IGRA)", HealthResultConstants.Negative, expiry: new LocalDate(2027, 1, 1));

        Assert.Equal(new LocalDate(2027, 1, 1), created.ExpiryDate);
    }

    [Fact]
    public async Task Create_ADeclinedFlu_IsAllowed_ButADeclinedMmrIsNot()
    {
        var flu = await Create(CredentialTypeConstants.Immunization, "Influenza", HealthResultConstants.DeclinedWithExemption);
        Assert.Equal(HealthResultConstants.DeclinedWithExemption, flu.Result);

        await Assert.ThrowsAnyAsync<Exception>(() => Create(CredentialTypeConstants.Immunization, "MMR", HealthResultConstants.DeclinedWithExemption));
    }

    [Fact]
    public async Task Create_AResultOnALicense_IsRefused()
        => await Assert.ThrowsAnyAsync<Exception>(() => Create(CredentialTypeConstants.StateLicense, null, HealthResultConstants.Clear));

    // ---- status ----

    [Fact]
    public async Task AnAdverseBackgroundCheck_IsFlagged_EvenWhenAPersonVerifiedTheEvidence()
    {
        var created = await Create(CredentialTypeConstants.BackgroundCheck, "Standard", HealthResultConstants.Adverse);
        AddVerification(created.CredentialId, VerificationStatusConstants.Verified, VerificationSourceConstants.ScreeningVendor);

        Assert.Equal(CredentialStatusConstants.Flagged, await Status.Recompute(created.CredentialId));
    }

    [Fact]
    public async Task AClearBackgroundCheck_IsVerifiedOnceChecked()
    {
        var created = await Create(CredentialTypeConstants.BackgroundCheck, "Standard", HealthResultConstants.Clear);
        AddVerification(created.CredentialId, VerificationStatusConstants.Verified, VerificationSourceConstants.ScreeningVendor);

        Assert.Equal(CredentialStatusConstants.Verified, await Status.Recompute(created.CredentialId));
    }

    [Fact]
    public async Task APositiveTbTest_IsFlagged_UntilALaterClearanceIsOnFile()
    {
        var positive = await Create(CredentialTypeConstants.TbTest, "TB (IGRA)", HealthResultConstants.Positive, new LocalDate(2026, 9, 1));
        AddVerification(positive.CredentialId, VerificationStatusConstants.Verified);
        Assert.Equal(CredentialStatusConstants.Flagged, await Status.Recompute(positive.CredentialId));

        // A chest X-ray read as clear, after the positive test.
        await Create(CredentialTypeConstants.TbTest, "TB (skin test)", HealthResultConstants.Clear, new LocalDate(2026, 9, 15));

        Assert.Equal(CredentialStatusConstants.Verified, await Status.Recompute(positive.CredentialId));
    }

    // ---- who may see it ----

    private async Task<DbEntity.Credential> HealthRow()
    {
        var created = await Create(CredentialTypeConstants.DrugScreen, "10-panel", HealthResultConstants.Negative);
        // Saving a record opens it once for the writer; the tests look at what happens afterwards.
        context.RecordAccess.RemoveRange(context.RecordAccess);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return await context.Credential.AsNoTracking().SingleAsync(x => x.Id == created.CredentialId);
    }

    [Fact]
    public async Task ARecruiter_SeesAHealthItemIsOnFile_ButNotItsResult()
    {
        await HealthRow();
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        var page = await Credentials.Get(new CredentialListQueryModel { ClinicianFilter = Clinician.Id });

        var item = Assert.Single(page.Items);
        Assert.True(item.IsRestricted);
        Assert.Null(item.Result);
        Assert.Null(item.ResultDate);
        Assert.Null(item.Number);
        Assert.Empty(context.RecordAccess);
    }

    [Fact]
    public async Task ACredentialer_SeesTheResult_AndEachViewIsLogged()
    {
        var row = await HealthRow();
        var credentialer = AddStaff(StaffRoleConstants.Credentialer);
        SignInAs(credentialer.Id);

        var item = await Credentials.Get(row.Id);

        Assert.False(item.IsRestricted);
        Assert.Equal(HealthResultConstants.Negative, item.Result);
        var log = await context.RecordAccess.AsNoTracking().SingleAsync();
        Assert.Equal(credentialer.Id, log.StaffUserId);
        Assert.Equal(row.Id, log.CredentialId);
        Assert.Equal(HealthRecordAccess.ViewItem, log.Action);
    }

    [Fact]
    public async Task TheClinician_SeesTheirOwnResult_AndNothingIsLogged()
    {
        var row = await HealthRow();
        SignInAs(Clinician.Id);

        var item = await Credentials.Get(row.Id);

        Assert.Equal(HealthResultConstants.Negative, item.Result);
        Assert.Empty(context.RecordAccess);
    }

    [Fact]
    public async Task ALicense_IsNeverRestricted()
    {
        AddCredential(Clinician.Id);
        SignInAs(AddStaff(StaffRoleConstants.Viewer).Id);

        var page = await Credentials.Get(new CredentialListQueryModel { ClinicianFilter = Clinician.Id });

        Assert.False(Assert.Single(page.Items).IsRestricted);
    }

    [Fact]
    public async Task AHealthDocument_IsHiddenFromARecruiter_AndRefusedToThem_ButLoggedForACredentialer()
    {
        var row = await HealthRow();
        var document = AddDocument(Clinician.Id, row.Id);
        var service = Documents(new InMemoryDocumentStore());
        // The file bytes are absent from the in-memory store; seed them so a permitted read succeeds.
        var store = new InMemoryDocumentStore();
        store.Put(document.StorageKey, [1, 2, 3, 4]);
        service = Documents(store);

        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);
        Assert.Empty((await service.GetForClinician(Clinician.Id)).Items);
        await Assert.ThrowsAsync<Nullref.Common.ModelBases.Exceptions.ForbiddenException>(() => service.GetContent(document.Id));

        var credentialer = AddStaff(StaffRoleConstants.Credentialer);
        SignInAs(credentialer.Id);
        Assert.Single((await service.GetForClinician(Clinician.Id)).Items);
        await service.GetContent(document.Id);
        var log = await context.RecordAccess.AsNoTracking().SingleAsync();
        Assert.Equal(HealthRecordAccess.DownloadDocument, log.Action);
        Assert.Equal(document.Id, log.CredentialDocumentId);
    }

    // ---- declination on a requirement line ----

    private async Task<ReadinessStatusConstants> FluAssignment(bool lineAcceptsDeclination)
    {
        var flu = await Create(CredentialTypeConstants.Immunization, "Influenza", HealthResultConstants.DeclinedWithExemption, new LocalDate(2026, 10, 1));
        AddVerification(flu.CredentialId, VerificationStatusConstants.Verified);
        await Status.Recompute(flu.CredentialId);
        var facility = AddFacility("TX");
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.Immunization, "Influenza", throughEnd: false, declination: lineAcceptsDeclination));
        var assignment = new DbEntity.Assignment { ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id, StartDate = Now.AddDays(30), EndDate = Now.AddDays(90) };
        context.Assignment.Add(assignment);
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return await Readiness.Recompute(assignment.Id);
    }

    [Fact]
    public async Task ADeclinedFlu_MeetsALineThatAcceptsDeclination()
        => Assert.Equal(ReadinessStatusConstants.Ready, await FluAssignment(true));

    [Fact]
    public async Task ADeclinedFlu_IsAGapWhereTheLineDoesNotAcceptIt()
        => Assert.Equal(ReadinessStatusConstants.NotReady, await FluAssignment(false));

    // ---- the lookup table ----

    [Fact]
    public async Task TheLookup_IsEditableByAnAdminOnly_AndRefusesADuplicate()
    {
        var service = new HealthItemTypeService(serviceConfiguration);
        var model = new SaveHealthItemTypeModel
        {
            CredentialType = CredentialTypeConstants.TbTest, SubType = "TB (QuantiFERON)", ValidityKind = HealthValidityKindConstants.Months, ValidityAmount = 6,
        };

        var saved = await service.Update(model);
        Assert.Equal(6, saved.ValidityAmount);
        await Assert.ThrowsAnyAsync<Exception>(() => service.Update(model));

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Assert.ThrowsAsync<Nullref.Common.ModelBases.Exceptions.ForbiddenException>(() => service.Update(model));
        Assert.Contains((await service.Get()).Items, x => x.SubType == "TB (QuantiFERON)");
    }
}
