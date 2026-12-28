using Nullref.Common.ModelBases.Exceptions;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.PartnerKey.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Models;
using Nullref.CredentialVault.DataStorage.Services.Core.Features.Standing.Utilities;
using Nullref.CredentialVault.Integrations.Hirehub.Models;
using NodaTime;

namespace Nullref.CredentialVault.DataStorage.Services.Core.Tests.Features.PartnerKey;

public class PartnerKeyTests : TestBase
{
    public PartnerKeyTests(ITestOutputHelper output) : base(output)
    {
    }

    private Core.Features.PartnerKey.Services.PartnerKeyService Keys => new(serviceConfiguration);

    [Fact]
    public async Task AnIssuedKeyIsShownOnce_AndOnlyItsHashIsStored()
    {
        var issued = await Keys.CreateKey(new IssuePartnerKeyModel { Name = "Partner job board" });

        Assert.StartsWith("cvk_", issued.Key);
        Assert.True(issued.Key.Length >= 32);
        var row = context.PartnerApiKey.Single();
        Assert.DoesNotContain(issued.Key, row.KeyHash);
        Assert.Equal(64, row.KeyHash.Length);
        Assert.Equal(issued.Key[..8], row.KeyPrefix);
        Assert.Equal("Partner job board", issued.Details.Name);
    }

    [Fact]
    public async Task ARightKeyAuthenticates_RecordsUseAndAWrongOrRevokedOneDoesNot()
    {
        var issued = await Keys.CreateKey(new IssuePartnerKeyModel { Name = "Partner job board" });

        Assert.Equal("Partner job board", await Keys.Authenticate(issued.Key, "BadgeRead"));
        Assert.Null(await Keys.Authenticate(issued.Key + "x", "BadgeRead"));
        Assert.Null(await Keys.Authenticate("short", "BadgeRead"));
        Assert.Null(await Keys.Authenticate(null, "BadgeRead"));

        var row = context.PartnerApiKey.Single();
        Assert.NotNull(row.LastUsedTimestamp);
        var used = context.IntegrationEvent.Single();
        Assert.Equal("JobBoard", used.Service);
        Assert.Equal("BadgeRead", used.Kind);

        await Keys.UpdateRevocation(issued.Details.PartnerApiKeyId);
        Assert.Null(await Keys.Authenticate(issued.Key, "BadgeRead"));
    }

    [Fact]
    public async Task OnlyAnAdminIssuesOrRevokes_AnyStaffMayList()
    {
        var issued = await Keys.CreateKey(new IssuePartnerKeyModel { Name = "Partner job board" });
        SignInAs(AddStaff(StaffRoleConstants.Recruiter).Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => Keys.CreateKey(new IssuePartnerKeyModel { Name = "Nope" }));
        await Assert.ThrowsAsync<ForbiddenException>(() => Keys.UpdateRevocation(issued.Details.PartnerApiKeyId));
        var list = await Keys.GetList();
        Assert.Single(list.Items!);
    }

    private static StandingModel Standing(CredentialStanding standing) => new()
    {
        Npi = "1234567893", Standing = standing, Total = 3, Verified = 3, AsOfTimestamp = new LocalDateTime(2026, 10, 27, 9, 0),
    };

    [Theory]
    [InlineData(CredentialStanding.Verified)]
    [InlineData(CredentialStanding.Expiring)]
    public void AVerifiedClinicianGetsABadgeWithTheDate(CredentialStanding standing)
    {
        var svg = StandingBadge.Render(Standing(standing));
        Assert.NotNull(svg);
        Assert.StartsWith("<svg", svg);
        Assert.Contains("Verified by Credential Vault", svg);
        Assert.Contains("27 Oct 2026", svg);
        Assert.DoesNotContain("1234567893", svg);
    }

    [Theory]
    [InlineData(CredentialStanding.Incomplete)]
    [InlineData(CredentialStanding.Blocked)]
    public void ANotVerifiedClinicianGetsNoBadge(CredentialStanding standing)
        => Assert.Null(StandingBadge.Render(Standing(standing)));
}
