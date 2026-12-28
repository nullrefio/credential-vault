using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.RequirementSet.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.RequirementSet;

public class RequirementSetServiceTests : TestBase
{
    public RequirementSetServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private RequirementSetService Sets => new(serviceConfiguration, Readiness);

    private static RequirementItemInputModel Line(CredentialTypeConstants type, string? sub = null)
        => new() { CredentialType = type, SubType = sub };

    private async Task<DbEntity.RequirementSet> Library()
    {
        var set = AddRequirementSet(null,
            Req(CredentialTypeConstants.StateLicense, compact: true),
            Req(CredentialTypeConstants.LifeSupportCertificate, "ACLS"));
        set.Name = "RN – ICU";
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return set;
    }

    [Fact]
    public async Task Create_CopyingALibrarySet_BringsItsLinesAndStaysIndependent()
    {
        var library = await Library();
        var facility = AddFacility();

        var copy = await Sets.Create(new CreateRequirementSetModel { FacilityId = facility.Id, Name = "Memorial ICU RN", CopyFromRequirementSetId = library.Id });
        var changed = await Sets.Update(new UpdateRequirementSetModel
        {
            RequirementSetId = copy.RequirementSetId,
            Name = copy.Name,
            Items = copy.Items.Where(x => x.SubType != "ACLS").Select(x => new RequirementItemInputModel { RequirementItemId = x.RequirementItemId, CredentialType = x.CredentialType, AcceptsCompactLicense = x.AcceptsCompactLicense }).ToList(),
        });

        Assert.Equal(2, copy.Items.Count);
        Assert.Equal("Registered Nurse", copy.Profession);
        Assert.False(copy.IsLibrary);
        Assert.Equal(facility.Id, copy.FacilityId);
        Assert.Single(changed.Items);
        Assert.Equal(2, (await Sets.Get(library.Id)).Items.Count);
    }

    [Fact]
    public async Task Create_TheSameKindTwice_IsRefused()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() => Sets.Create(new CreateRequirementSetModel
        {
            Name = "Bad",
            Items = [Line(CredentialTypeConstants.LifeSupportCertificate, "ACLS"), Line(CredentialTypeConstants.LifeSupportCertificate, "acls")],
        }));
    }

    [Fact]
    public async Task Create_ACompactLicenseOnAnythingButAStateLicense_IsRefused()
    {
        var line = Line(CredentialTypeConstants.LifeSupportCertificate);
        line.AcceptsCompactLicense = true;

        await Assert.ThrowsAsync<RequestValidationException>(() => Sets.Create(new CreateRequirementSetModel { Name = "Bad", Items = [line] }));
    }

    [Fact]
    public async Task Update_ReordersEditsAddsAndRemovesLines_AndDropsTheGapsOfARemovedLine()
    {
        var facility = AddFacility();
        var set = AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense), Req(CredentialTypeConstants.LifeSupportCertificate, "BLS"));
        var assignment = new DbEntity.Assignment
        {
            ClinicianId = Clinician.Id, FacilityId = facility.Id, RequirementSetId = set.Id,
            StartDate = Now.AddDays(10), EndDate = Now.AddDays(100),
        };
        context.Assignment.Add(assignment);
        context.AssignmentGap.Add(new DbEntity.AssignmentGap { AssignmentId = assignment.Id, RequirementItemId = set.RequirementItemList.Last().Id, Kind = GapKindConstants.Missing });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var before = await Sets.Get(set.Id);
        var updated = await Sets.Update(new UpdateRequirementSetModel
        {
            RequirementSetId = set.Id,
            Name = "Renamed",
            Items =
            [
                Line(CredentialTypeConstants.TbTest),
                new RequirementItemInputModel { RequirementItemId = before.Items[0].RequirementItemId, CredentialType = CredentialTypeConstants.StateLicense, IsOptional = true },
            ],
        });

        Assert.Equal("Renamed", updated.Name);
        Assert.Equal([CredentialTypeConstants.TbTest, CredentialTypeConstants.StateLicense], updated.Items.Select(x => x.CredentialType));
        Assert.True(updated.Items[1].IsOptional);
        // The removed line's gap is gone; the assignment is rechecked against the new lines (a TB test is now missing).
        var removedId = before.Items.Last().RequirementItemId;
        Assert.DoesNotContain(context.AssignmentGap, x => x.RequirementItemId == removedId);
        Assert.Contains(context.AssignmentGap, x => x.Kind == GapKindConstants.Missing);
    }

    [Fact]
    public async Task Update_ALineFromAnotherSet_IsRefused()
    {
        var one = AddRequirementSet(null, Req(CredentialTypeConstants.StateLicense));
        var other = AddRequirementSet(null, Req(CredentialTypeConstants.TbTest));
        context.ChangeTracker.Clear();
        var foreign = await Sets.Get(other.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => Sets.Update(new UpdateRequirementSetModel
        {
            RequirementSetId = one.Id,
            Name = "x",
            Items = [new RequirementItemInputModel { RequirementItemId = foreign.Items[0].RequirementItemId, CredentialType = CredentialTypeConstants.TbTest }],
        }));
    }

    [Fact]
    public async Task List_FiltersByFacilityAndLibrary()
    {
        var facility = AddFacility();
        AddRequirementSet(null, Req(CredentialTypeConstants.StateLicense));
        AddRequirementSet(facility.Id, Req(CredentialTypeConstants.StateLicense));
        context.ChangeTracker.Clear();

        Assert.Single((await Sets.Get(new RequirementSetQueryModel { LibraryFilter = true })).Items);
        Assert.Single((await Sets.Get(new RequirementSetQueryModel { FacilityId = facility.Id })).Items);
        Assert.Equal(2, (await Sets.Get(new RequirementSetQueryModel())).Items.Count);
    }

    [Fact]
    public async Task Write_NeedsAdminOrCredentialer()
    {
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Sets.Create(new CreateRequirementSetModel { Name = "x", Items = [Line(CredentialTypeConstants.TbTest)] }));
        Assert.Empty((await Sets.Get(new RequirementSetQueryModel())).Items);
    }
}
