using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Reference.Services;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.Reference;

public class ReferenceServiceTests : TestBase
{
    public ReferenceServiceTests(ITestOutputHelper output) : base(output)
    {
    }

    private ReferenceService References => new(serviceConfiguration, notifications);

    private async Task<string> RequestAs(Guid callerId, Guid? clinicianId = null)
    {
        SignInAs(callerId);
        await References.Request(new CreateReferenceRequestModel
        {
            ClinicianId = clinicianId ?? Clinician.Id,
            RefereeName = "Dr. Referee",
            RefereeEmail = "Referee@Example.com",
        });
        return notifications.ReferenceRequests.Last().Token;
    }

    private static SubmitReferenceModel Answer(string token) => new()
    {
        Token = token,
        Relationship = "Supervising physician",
        HowLong = "4 years",
        Rating = 5,
        WouldRecommend = true,
        Comments = "Excellent.",
    };

    [Fact]
    public async Task Request_StoresOnlyTheHashAndSendsTheRawToken()
    {
        var token = await RequestAs(Admin.Id);

        var stored = await context.ReferenceRequest.AsNoTracking().SingleAsync();
        Assert.Equal(SecureToken.Hash(token), stored.TokenHash);
        Assert.NotEqual(token, stored.TokenHash);
        Assert.Equal("referee@example.com", stored.RefereeEmail);
        Assert.Equal(Now.AddDays(14), stored.ExpiresTimestamp);
        Assert.Equal("referee@example.com", notifications.ReferenceRequests.Single().Email);
    }

    [Fact]
    public async Task Request_ByTheClinicianThemselves_Allowed()
    {
        await RequestAs(Clinician.Id);

        Assert.Equal(1, await context.ReferenceRequest.CountAsync());
    }

    [Fact]
    public async Task Request_ByAnotherClinician_Forbidden()
    {
        var other = AddClinician();

        await Assert.ThrowsAsync<ForbiddenException>(() => RequestAs(other.Id, Clinician.Id));
    }

    [Fact]
    public async Task Request_ByAViewer_Forbidden()
        => await Assert.ThrowsAsync<ForbiddenException>(() => RequestAs(AddStaff(StaffRoleConstants.Viewer).Id));

    [Fact]
    public async Task Request_ElevenOutstanding_TheEleventhRejected()
    {
        for (var i = 0; i < ReferenceService.MaxOutstandingPerClinician; i++)
            await RequestAs(Admin.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => RequestAs(Admin.Id));
    }

    [Fact]
    public async Task Request_CredentialOfAnotherClinician_Rejected()
    {
        var foreign = AddCredential(AddClinician().Id);
        SignInAs(Admin.Id);

        await Assert.ThrowsAsync<RequestValidationException>(() => References.Request(new CreateReferenceRequestModel
        {
            ClinicianId = Clinician.Id,
            CredentialId = foreign.Id,
            RefereeName = "Dr. Referee",
            RefereeEmail = "referee@example.com",
        }));
    }

    [Fact]
    public async Task GetForm_ValidToken_ShowsOnlyTheNameAndProfession()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();

        var form = await References.GetForm(token);

        Assert.Equal($"{Clinician.FirstName} {Clinician.LastName}", form.ClinicianName);
        Assert.Equal(Clinician.Profession, form.Profession);
    }

    [Fact]
    public async Task GetForm_UnknownAndExpiredTokens_AreTheSameFailure()
    {
        var token = await RequestAs(Admin.Id);
        Now = Now.AddDays(15);
        SignOut();

        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => References.GetForm("nope"));
        var expired = await Assert.ThrowsAsync<UnauthorizedException>(() => References.GetForm(token));

        Assert.Equal(unknown.Message, expired.Message);
    }

    [Fact]
    public async Task Submit_Valid_ReceivedAndTheLinkWorksOnce()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();

        await References.Submit(Answer(token));

        var stored = await context.ReferenceRequest.AsNoTracking().SingleAsync();
        Assert.Equal(ReferenceStatusConstants.Received, stored.Status);
        Assert.Equal(5, stored.Responses!.Rating);
        Assert.Equal(Now, stored.RespondedTimestamp);
        await Assert.ThrowsAsync<UnauthorizedException>(() => References.Submit(Answer(token)));
        await Assert.ThrowsAsync<UnauthorizedException>(() => References.GetForm(token));
    }

    [Fact]
    public async Task Submit_Declined_RecordedWithoutAnswers()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();

        await References.Submit(new SubmitReferenceModel { Token = token, Declined = true });

        var stored = await context.ReferenceRequest.AsNoTracking().SingleAsync();
        Assert.Equal(ReferenceStatusConstants.Declined, stored.Status);
        Assert.Null(stored.Responses);
    }

    [Fact]
    public async Task Submit_MissingRatingOrRelationship_Rejected()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();

        var answer = Answer(token);
        answer.Rating = null;
        answer.Relationship = null;

        await Assert.ThrowsAsync<RequestValidationException>(() => References.Submit(answer));
    }

    [Fact]
    public async Task Submit_HtmlInFreeText_IsSanitised()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();
        var answer = Answer(token);
        answer.Comments = "<script>alert(1)</script>Very good<img src=x onerror=alert(2)>";

        await References.Submit(answer);

        var comments = (await context.ReferenceRequest.AsNoTracking().SingleAsync()).Responses!.Comments;
        Assert.DoesNotContain("<script", comments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", comments, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Very good", comments);
    }

    [Fact]
    public async Task Submit_AfterExpiry_Rejected()
    {
        var token = await RequestAs(Admin.Id);
        Now = Now.AddDays(15);
        SignOut();

        await Assert.ThrowsAsync<UnauthorizedException>(() => References.Submit(Answer(token)));
    }

    [Fact]
    public async Task MarkVerified_OnlyAReceivedReference()
    {
        var token = await RequestAs(Admin.Id);
        var id = (await context.ReferenceRequest.AsNoTracking().SingleAsync()).Id;

        await Assert.ThrowsAsync<RequestValidationException>(() => References.MarkVerified(id)); // still Requested

        SignOut();
        await References.Submit(Answer(token));
        SignInAs(Admin.Id);
        var verified = await References.MarkVerified(id);

        Assert.Equal(ReferenceStatusConstants.Verified, verified.Status);
        Assert.Equal(Admin.Id, verified.VerifiedByUserId);
    }

    [Fact]
    public async Task MarkVerified_AsRecruiter_Forbidden()
    {
        var token = await RequestAs(Admin.Id);
        SignOut();
        await References.Submit(Answer(token));
        var id = (await context.ReferenceRequest.AsNoTracking().SingleAsync()).Id;
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => References.MarkVerified(id));
    }

    [Fact]
    public async Task GetForClinician_UnansweredPastExpiry_ReadsAsExpired()
    {
        await RequestAs(Admin.Id);
        Now = Now.AddDays(15);

        var list = await References.GetForClinician(Clinician.Id);

        Assert.Equal(ReferenceStatusConstants.Expired, Assert.Single(list.Items).Status);
    }
}
