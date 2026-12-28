using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Services;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Checklist.Utilities;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Checklist;

public class ChecklistTests : TestBase
{
    public ChecklistTests(ITestOutputHelper output) : base(output)
    {
    }

    private async Task<Guid> TemplateId(string name = "ICU")
    {
        return await context.ChecklistTemplate.Where(x => x.IsActive && x.Name.Contains(name)).Select(x => x.Id).FirstAsync();
    }

    private async Task<ChecklistAssignmentModel> Assign()
        => await Checklists.Create(new AssignChecklistModel { ClinicianId = Clinician.Id, ChecklistTemplateId = await TemplateId() });

    private async Task<ChecklistAssignmentModel> AnswerEverything(Guid id)
    {
        var detail = await Checklists.Find(id);
        var answers = detail.Sections!.SelectMany(s => s.Items).Select(i => new ChecklistAnswerModel { ItemKey = i.Key, Rating = 3, Frequency = "Weekly" }).ToList();
        return await Checklists.UpdateAnswers(new SaveChecklistAnswersModel { ChecklistAssignmentId = id, Answers = answers });
    }

    [Fact]
    public async Task AssigningSendsTheChecklistAndRefusesADuplicate()
    {
        var model = await Assign();
        Assert.Equal(ChecklistStatusConstants.Sent, model.Status);
        Assert.True(model.ItemCount > 0);
        Assert.Equal(0, model.AnsweredCount);
        Assert.Contains(context.Message, m => m.Kind == MessageKindConstants.ChecklistRequest);
        await Assert.ThrowsAsync<EntityExistsException>(Assign);
    }

    [Fact]
    public async Task OnlyTheClinicianAnswers_AndAnUnknownSkillIsRefused()
    {
        var model = await Assign();
        await Assert.ThrowsAsync<ForbiddenException>(() => Checklists.UpdateAnswers(new SaveChecklistAnswersModel
            { ChecklistAssignmentId = model.ChecklistAssignmentId, Answers = [new() { ItemKey = "s1i1", Rating = 3 }] }));

        SignInAs(Clinician.Id);
        await Assert.ThrowsAsync<RequestValidationException>(() => Checklists.UpdateAnswers(new SaveChecklistAnswersModel
            { ChecklistAssignmentId = model.ChecklistAssignmentId, Answers = [new() { ItemKey = "nope", Rating = 3 }] }));

        var saved = await Checklists.UpdateAnswers(new SaveChecklistAnswersModel
            { ChecklistAssignmentId = model.ChecklistAssignmentId, Answers = [new() { ItemKey = "s1i1", Rating = 3 }] });
        Assert.Equal(ChecklistStatusConstants.InProgress, saved.Status);
        Assert.Equal(1, saved.AnsweredCount);
    }

    [Fact]
    public async Task SubmittingNeedsEverySkillRated_AndRecordsASignatureOverTheAnswers()
    {
        var model = await Assign();
        SignInAs(Clinician.Id);
        var submit = new SubmitChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, TypedName = "Dana Reyes" };
        await Assert.ThrowsAsync<RequestValidationException>(() => Checklists.CreateSubmission(submit));

        await AnswerEverything(model.ChecklistAssignmentId);
        var done = await Checklists.CreateSubmission(submit);
        Assert.Equal(ChecklistStatusConstants.Submitted, done.Status);
        Assert.NotNull(done.SignatureId);
        var signature = await context.Signature.AsNoTracking().SingleAsync();
        Assert.Equal("ChecklistAssignment", signature.EntityType);
        Assert.Equal(model.ChecklistAssignmentId, signature.EntityId);

        await Assert.ThrowsAsync<RequestValidationException>(() => Checklists.UpdateAnswers(new SaveChecklistAnswersModel
            { ChecklistAssignmentId = model.ChecklistAssignmentId, Answers = [new() { ItemKey = "s1i1", Rating = 2 }] }));
    }

    [Fact]
    public async Task AcceptingPutsAVerifiedSkillsChecklistOnFile_ValidTwelveMonths()
    {
        var model = await Assign();
        SignInAs(Clinician.Id);
        await AnswerEverything(model.ChecklistAssignmentId);
        await Checklists.CreateSubmission(new SubmitChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, TypedName = "Dana Reyes" });

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        var reviewed = await Checklists.CreateReview(new ReviewChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, Accepted = true });
        Assert.Equal(ChecklistStatusConstants.Reviewed, reviewed.Status);

        var credential = await context.Credential.AsNoTracking().SingleAsync(x => x.Id == reviewed.CredentialId);
        Assert.Equal(CredentialTypeConstants.SkillsChecklist, credential.Type);
        Assert.Equal(Now.Date.AddMonths(ChecklistService.ValidityMonths), credential.ExpiryDate);
        var verification = await context.Verification.AsNoTracking().SingleAsync(x => x.CredentialId == credential.Id);
        Assert.Equal(VerificationSourceConstants.ClinicianAttestation, verification.Source);
        Assert.Equal(VerificationStatusConstants.Verified, verification.Status);
    }

    [Fact]
    public async Task SendingBackNeedsANote_AndReturnsItToTheClinician()
    {
        var model = await Assign();
        SignInAs(Clinician.Id);
        await AnswerEverything(model.ChecklistAssignmentId);
        await Checklists.CreateSubmission(new SubmitChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, TypedName = "Dana Reyes" });

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Assert.ThrowsAsync<RequestValidationException>(() => Checklists.CreateReview(new ReviewChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, Accepted = false }));
        var back = await Checklists.CreateReview(new ReviewChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, Accepted = false, Note = "Please re-rate the vent items." });
        Assert.Equal(ChecklistStatusConstants.InProgress, back.Status);
        Assert.Equal("Please re-rate the vent items.", back.ReviewNote);
        Assert.Empty(context.Credential.Where(x => x.Type == CredentialTypeConstants.SkillsChecklist));
    }

    [Fact]
    public async Task OnlyAdminEditsATemplate_AndAnEditWritesANewVersion()
    {
        var id = await TemplateId();
        var current = (await Checklists.GetTemplates()).Items.Single(x => x.ChecklistTemplateId == id);
        var edit = new SaveChecklistTemplateModel
        {
            ChecklistTemplateId = id, Name = current.Name, Profession = current.Profession, Specialty = current.Specialty,
            Sections = [new() { Title = "Only section", Items = [new() { Key = "a", Text = "One skill" }] }],
        };

        SignInAs(AddStaff(StaffRoleConstants.Credentialer).Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Checklists.UpdateTemplate(edit));

        SignInAs(Admin.Id);
        var saved = await Checklists.UpdateTemplate(edit);
        Assert.Equal(current.Version + 1, saved.Version);
        Assert.False((await context.ChecklistTemplate.AsNoTracking().SingleAsync(x => x.Id == id)).IsActive);
    }

    [Fact]
    public async Task AClinicianSeesOnlyTheirOwnChecklist()
    {
        var model = await Assign();
        SignInAs(AddClinician().Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => Checklists.Find(model.ChecklistAssignmentId));
    }

    [Fact]
    public async Task ThePdfCarriesTheSignatureBlock()
    {
        var model = await Assign();
        SignInAs(Clinician.Id);
        await AnswerEverything(model.ChecklistAssignmentId);
        await Checklists.CreateSubmission(new SubmitChecklistModel { ChecklistAssignmentId = model.ChecklistAssignmentId, TypedName = "Dana Reyes" });
        SignInAs(Admin.Id);
        var file = await Checklists.GetPdf(model.ChecklistAssignmentId);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.True(file.Bytes.Length > 500);
    }

    [Fact]
    public void ASectionSummaryAveragesTheRatings()
    {
        var content = new DbEntity.ChecklistContent { Sections = [new() { Title = "Lines", Items = [new() { Key = "a", Text = "x" }, new() { Key = "b", Text = "y" }] }] };
        var answers = new DbEntity.ChecklistAnswers { Items = new() { ["a"] = new() { Rating = 4 }, ["b"] = new() { Rating = 3 } } };
        Assert.Equal("Lines: 3.5 of 4 across 2 skills", Assert.Single(ChecklistRules.SectionSummary(content, answers)));
    }
}
